using Microsoft.JSInterop;

namespace Phase10.Web.Components;

/// <summary>Weiß, ob gerade das zweispaltige Tablet-Layout gilt (gleiche Bedingung wie "tablet:" im CSS).</summary>
public sealed class ScreenInfo : IDisposable
{
    private readonly DotNetObjectReference<ScreenInfo> _self;

    public ScreenInfo(IJSRuntime js)
    {
        _self = DotNetObjectReference.Create(this);
        IsTablet = ((IJSInProcessRuntime)js).Invoke<bool>("phase10.watchTablet", _self);
    }

    public bool IsTablet { get; private set; }

    public event Action? Changed;

    [JSInvokable]
    public void OnTabletChanged(bool isTablet)
    {
        IsTablet = isTablet;
        Changed?.Invoke();
    }

    public void Dispose() => _self.Dispose();
}
