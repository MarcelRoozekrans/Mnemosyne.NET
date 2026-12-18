namespace Mnemosyne.NET;

/// <summary>One step of a procedure the <c>find_procedure</c> tool returns.</summary>
/// <param name="Tool">The step's tool, else its node name, else its node type.</param>
/// <param name="Arguments">The names of the arguments the step passed, empty when the Reasonlet does not list any.</param>
internal sealed record FindProcedureStep(string Tool, IReadOnlyList<string> Arguments);
