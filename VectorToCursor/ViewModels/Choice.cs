namespace VectorToCursor.ViewModels;

internal sealed record Choice<T>(string Label, T Value)
{
    public override string ToString() => Label;
}
