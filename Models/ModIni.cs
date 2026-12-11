namespace AliceToolkit.Models;

public sealed record ModIni(
    string Name,
    string RelativePath,
    bool Enabled,
    bool HasDisabledParent,
    string Tags)
{
    public bool CanToggle => !HasDisabledParent;
}
