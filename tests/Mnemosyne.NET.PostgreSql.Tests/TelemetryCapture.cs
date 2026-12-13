using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Mnemosyne.NET.Abstractions;

namespace Mnemosyne.NET.PostgreSql.Tests;

/// <summary>
/// Captures what Mnemosyne emits inside one test: its activities and its measurements. Shared with the unit tests,
/// which link this file.
/// </summary>
/// <remarks>
/// Listeners are global, so a test in another class that runs at the same time is heard too. The capture starts its
/// own parent activity in a new random trace, never in the trace of an ambient activity the test host may have set.
/// That parent becomes <see cref="Activity.Current"/> for the rest of the test and flows into every call it awaits;
/// disposing the capture restores the ambient activity. The capture keeps only what belongs to the parent's trace:
/// an activity by its <see cref="Activity.TraceId"/>, and a measurement by the trace of
/// <see cref="Activity.Current"/> when it is recorded. A measurement callback runs
/// synchronously on the recording call, inside that call's execution context, so it sees the trace of the test that
/// made the call, never another's.
/// </remarks>
internal sealed class TelemetryCapture : IDisposable
{
    private readonly Activity? _ambient;
    private readonly Activity _parent;
    private readonly ActivityListener _activityListener;
    private readonly MeterListener _meterListener;
    private readonly ConcurrentQueue<Activity> _activities = new();
    private readonly ConcurrentQueue<CapturedMeasurement> _measurements = new();

    public TelemetryCapture()
    {
        _activityListener = new ActivityListener
        {
            ShouldListenTo = source => string.Equals(source.Name, MnemosyneTelemetry.ActivitySourceName, StringComparison.Ordinal),
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity =>
            {
                // The parent is started before the listener is added, so it is set whenever this runs.
                if (activity.TraceId == _parent!.TraceId)
                {
                    _activities.Enqueue(activity);
                }
            },
        };
        _meterListener = new MeterListener
        {
            InstrumentPublished = (instrument, listener) =>
            {
                if (string.Equals(instrument.Meter.Name, MnemosyneTelemetry.MeterName, StringComparison.Ordinal))
                {
                    listener.EnableMeasurementEvents(instrument);
                }
            },
        };
        _meterListener.SetMeasurementEventCallback<long>((instrument, value, tags, _) => Record(instrument, value, tags));
        _meterListener.SetMeasurementEventCallback<int>((instrument, value, tags, _) => Record(instrument, value, tags));
        _meterListener.SetMeasurementEventCallback<double>((instrument, value, tags, _) => Record(instrument, value, tags));

        // The parent first, so that nothing is heard before there is a trace to match. Its trace is new and random rather
        // than inherited from an ambient activity the test host may have set, which every test would share.
        _ambient = Activity.Current;
        _parent = new Activity("telemetry-test").SetParentId(ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom()).Start();
        ActivitySource.AddActivityListener(_activityListener);
        _meterListener.Start();
    }

    /// <summary>The Mnemosyne activities of this test's trace that have stopped, in the order they stopped.</summary>
    public IReadOnlyList<Activity> Activities => [.. _activities];

    /// <summary>The Mnemosyne measurements recorded in this test's trace, in the order they were recorded.</summary>
    public IReadOnlyList<CapturedMeasurement> Measurements => [.. _measurements];

    /// <summary>
    /// Returns every text the signals carry: each activity's names, status, trace state, links, tags, baggage and
    /// events, and each measurement's instrument and tags, with every tag as its key and its invariant value.
    /// </summary>
    public static List<string?> EmittedTexts(IReadOnlyList<Activity> activities, IReadOnlyList<CapturedMeasurement> measurements)
    {
        var emitted = new List<string?>();
        foreach (var activity in activities)
        {
            emitted.Add(activity.DisplayName);
            emitted.Add(activity.OperationName);
            emitted.Add(activity.StatusDescription);
            emitted.Add(activity.TraceStateString);
            foreach (var link in activity.Links)
            {
                emitted.Add(link.Context.TraceState);
                AddTags(emitted, link.Tags ?? []);
            }

            AddTags(emitted, activity.TagObjects);
            foreach (var item in activity.Baggage)
            {
                emitted.Add(item.Key);
                emitted.Add(item.Value);
            }

            foreach (var recorded in activity.Events)
            {
                emitted.Add(recorded.Name);
                AddTags(emitted, recorded.Tags);
            }
        }

        foreach (var measurement in measurements)
        {
            emitted.Add(measurement.Instrument);
            AddTags(emitted, measurement.Tags);
        }

        return emitted;
    }

    /// <summary>The measurements of one instrument.</summary>
    public IReadOnlyList<CapturedMeasurement> Of(string instrument) => [.. _measurements.Where(m => string.Equals(m.Instrument, instrument, StringComparison.Ordinal))];

    public void Dispose()
    {
        _meterListener.Dispose();
        _activityListener.Dispose();
        _parent.Stop();
        Activity.Current = _ambient;
    }

    private void Record(Instrument instrument, double value, ReadOnlySpan<KeyValuePair<string, object?>> tags)
    {
        if (Activity.Current?.TraceId == _parent.TraceId)
        {
            _measurements.Enqueue(new CapturedMeasurement(instrument.Name, value, tags.ToArray()));
        }
    }

    private static void AddTags(List<string?> emitted, IEnumerable<KeyValuePair<string, object?>> tags)
    {
        foreach (var tag in tags)
        {
            emitted.Add(tag.Key);
            emitted.Add(Convert.ToString(tag.Value, System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}

/// <summary>One measurement, with its tags.</summary>
internal sealed record CapturedMeasurement(string Instrument, double Value, KeyValuePair<string, object?>[] Tags)
{
    /// <summary>The value of a tag, or null when the measurement has no such tag.</summary>
    public object? Tag(string key) => Tags.FirstOrDefault(tag => string.Equals(tag.Key, key, StringComparison.Ordinal)).Value;
}
