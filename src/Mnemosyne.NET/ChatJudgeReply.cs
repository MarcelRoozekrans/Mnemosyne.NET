namespace Mnemosyne.NET;

/// <summary>The chat judge's reply, once it has passed strict parsing.</summary>
/// <param name="Worked">Whether the answer resolves the question by following the procedure.</param>
/// <param name="Confidence">How sure the model is of <paramref name="Worked"/>, in [0, 1].</param>
internal readonly record struct ChatJudgeReply(bool Worked, double Confidence);
