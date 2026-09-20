
using CodeX.Core.Engine;
using System;
using System.Drawing;

namespace CodeX.Core.Rendering.DirectX
{
    public interface DXForm
    {
        event EventHandler DXFormLoaded;
        event EventHandler DXFormClosing;
        event EventHandler DXFormResized;
        event EventHandler DXFormResizeBegin;
        event EventHandler DXFormResizeEnd;
        IntPtr GetHandle();
        Size GetSize();
        bool GetIsMinimized();
        bool GetIsMaximized();
        bool GetIsActive();
        bool GetIsDisposed();
        bool GetUseLoadingScene();
        bool ConfirmQuit();
        void Quit();
        void UpdateStatus(string message);
        void ShowErrorMessage(string message, Exception ex = null);
        void ShowGamesConfig(Action onChanged = null);
        void SetCursorHidden(bool hidden);
        void SetCursorType(InputMouseCursor type);
        void SetWindowState(bool maximised, bool formborder);
    }
}
