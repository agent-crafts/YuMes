namespace YuMes.Agentic.Context;

/// <summary>Configures the limits for host-supplied context.</summary>
public sealed class ContextOptions
{
    /// <summary>Maximum number of items. Defaults to 32.</summary>
    public int MaxItems { get; set; } = 32;

    /// <summary>Maximum name length in UTF-16 code units. Defaults to 128.</summary>
    public int MaxNameLength { get; set; } = 128;

    /// <summary>Maximum content length in UTF-16 code units. Defaults to 8,000.</summary>
    public int MaxContentLength { get; set; } = 8_000;

    /// <summary>Maximum combined name and content length. Defaults to 32,000.</summary>
    public int MaxTotalLength { get; set; } = 32_000;

    internal void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxItems);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxNameLength);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxContentLength);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxTotalLength);
    }
}
