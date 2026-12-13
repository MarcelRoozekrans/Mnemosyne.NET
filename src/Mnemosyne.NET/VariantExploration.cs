namespace Mnemosyne.NET;

/// <summary>How <see cref="VariantSelector"/> chooses between the variants of one lineage.</summary>
public enum VariantExploration
{
    /// <summary>Always return the best-ranked variant of each lineage.</summary>
    None,

    /// <summary>
    /// Draw each variant's success rate from its Beta posterior and return the highest draw. A lineage with a version
    /// below <see cref="VariantSelectionOptions.MinTrials"/> runs skips the draw and serves its least-run version.
    /// </summary>
    Thompson,
}
