using System.Runtime.InteropServices;
using Microsoft.UI.Xaml.Controls;

namespace PlayerTrial.Player;

/// <summary>
/// Shows mpv's own swap chain in a XAML panel, so Windows draws ordinary controls over the picture.
/// Used on the window's thread only.
/// </summary>
internal sealed unsafe class PanelPicture(SwapChainPanel panel)
{
    /// <summary>From microsoft.ui.xaml.media.dxinterop.idl.</summary>
    private static readonly Guid PanelNative = new("63aad0b8-7c24-40ff-85a8-640d944cc325");

    /// <summary>IDXGISwapChain2, from dxgi1_3.idl.</summary>
    private static readonly Guid SwapChain2 = new("a8be2ac4-199f-4946-b331-79599fb98de7");
    private const int SetSwapChainSlot = 3;
    private const int SetMatrixTransformSlot = 34;

    private nint swapChain;

    public bool IsAttached => swapChain != 0;

    public void Attach(nint next)
    {
        if (next == swapChain) return;
        SetSwapChain(next);
        swapChain = next;
        Rescale();
    }

    public void Detach() => Attach(0);

    /// <summary>
    /// The panel shows one swap chain pixel per XAML unit. mpv draws in the screen's pixels, so on a
    /// scaled screen the picture is shrunk back, and stays sharp.
    /// </summary>
    public void Rescale()
    {
        if (swapChain == 0 || Marshal.QueryInterface(swapChain, in SwapChain2, out var chain) != 0) return;
        var matrix = stackalloc float[6] { 1 / panel.CompositionScaleX, 0, 0, 1 / panel.CompositionScaleY, 0, 0 };
        var result = ((delegate* unmanaged[Stdcall]<nint, float*, int>)Slot(chain, SetMatrixTransformSlot))(chain, matrix);
        Marshal.Release(chain);
        Marshal.ThrowExceptionForHR(result);
    }

    private void SetSwapChain(nint next)
    {
        var unknown = ((WinRT.IWinRTObject)panel).NativeObject.ThisPtr;
        Marshal.ThrowExceptionForHR(Marshal.QueryInterface(unknown, in PanelNative, out var native));
        var result = ((delegate* unmanaged[Stdcall]<nint, nint, int>)Slot(native, SetSwapChainSlot))(native, next);
        Marshal.Release(native);
        Marshal.ThrowExceptionForHR(result);
    }

    private static nint Slot(nint instance, int index) => (*(nint**)instance)[index];
}
