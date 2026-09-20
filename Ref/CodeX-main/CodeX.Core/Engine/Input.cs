using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using SharpDX.XInput;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Numerics;
using System.Text;

namespace CodeX.Core.Engine
{

    public class InputManager
    {
        public CodeXCore Core;

        public Controller Controller = null;
        public State ControllerState;
        public State ControllerStatePrev;
        public Vector4 MainAxes = Vector4.Zero;
        public Vector4 MainAxesPrev = Vector4.Zero;
        public Vector2 Triggers = Vector2.Zero;
        public Vector2 TriggersPrev = Vector2.Zero;
        public GamepadButtonFlags GamepadButtons;
        public bool XInputEnabled = false;
        public float LThumbX = 0; //left stick X axis
        public float LThumbY = 0; //left stick Y axis
        public float RThumbX = 0; //right stick X axis
        public float RThumbY = 0; //right stick Y axis
        public float LTrigger = 0; //left trigger value
        public float RTrigger = 0; //right trigger value
        public static Setting LThumbSensitivity = Settings.Register("Input.LThumbSensitivity", SettingType.Float, 2.0f);
        public static Setting RThumbSensitivity = Settings.Register("Input.RThumbSensitivity", SettingType.Float, 2.0f);
        public static Setting LThumbInvert = Settings.Register("Input.LThumbInvert", SettingType.Bool, false);
        public static Setting RThumbInvert = Settings.Register("Input.RThumbInvert", SettingType.Bool, false);



        public volatile bool AltPressed = false;
        public volatile bool CtrlPressed = false;
        public volatile bool ShiftPressed = false;
        public ulong[] KeyStates = new ulong[1024]; //64 keys per value
        public ulong[] KeyStatesCur = new ulong[1024];
        public ulong[] KeyStatesPrev = new ulong[1024];
        public bool KeyControlDisableThisFrame = false;
        public bool KeyControlDisabled = false;//read-only stabilised version for other threads
        public object KeyStrokesSyncRoot = new object();
        public List<InputKeyStroke> KeyStrokesRaw = new List<InputKeyStroke>();//raw input from the form thread
        public List<InputKeyStroke> KeyStrokes = new List<InputKeyStroke>();//updated on main thread
        public InputKeys KeyModifiersRaw = InputKeys.None;
        public InputKeys KeyModifiers = InputKeys.None;//latest key modifiers value


        public static Setting ZoomSpeed = Settings.Register("Input.ZoomSpeed", SettingType.Float, 0.01f);
        public static Setting MouseInvert = Settings.Register("Input.MouseInvert", SettingType.Bool, false);
        public static Setting MouseSensitivity = Settings.Register("Input.MouseSensitivity", SettingType.Float, 0.005f);
        public static Setting MouseWheelSensitivity = Settings.Register("Input.MouseWheelSensitivity", SettingType.Float, 0.1f);
        public bool MouseLButtonDown = false;
        public bool MouseRButtonDown = false;
        public bool MouseMButtonDown = false;
        public int MouseX;
        public int MouseY;
        public Vector2I MouseDownPoint;
        public Vector2I MouseLastPoint;
        public object MouseControlSyncRoot = new object();
        public int MouseControlX = 0;
        public int MouseControlXDelta = 0;
        public int MouseControlY = 0;
        public int MouseControlYDelta = 0;
        public int MouseControlWheel = 0;
        public int MouseControlWheelDelta = 0;
        public InputMouseButtons MouseControlButtons = InputMouseButtons.None;
        public InputMouseButtons MouseControlButtonsPrev = InputMouseButtons.None;
        public bool MouseControlLBJustPressed = false;
        public bool MouseControlRBJustPressed = false;
        public bool MouseControlMBJustPressed = false;
        public bool MouseCursorVisible = true;
        public bool MouseControlDisableThisFrame = false;//flag to signal from UI to input to block mouse input
        public bool MouseControlDisabled = false;//flag indicating if UI has currently blocked the mouse input (stable version of above)
        public int MouseControlDisabledXDelta = 0;
        public int MouseControlDisabledYDelta = 0;
        public int MouseControlDisabledWheelDelta = 0;
        public float MouseControlXDeltaF = 0;//scaled by mouse sensitivity
        public float MouseControlYDeltaF = 0;
        public float MouseControlXDeltaT = 0;//toggled version of DeltaF depending on left drag control status
        public float MouseControlYDeltaT = 0;
        public float MouseControlWheelDeltaF = 0;
        public bool MouseControlLeftDragOnly = true;//if this is true, mouse control only moves when left button is down
        public bool MouseWrapWhenDragging = false;//keep mouse cursor within the window when dragging
        public InputMouseCursor MouseCursorType = InputMouseCursor.Default;
        public InputMouseCursor MouseCursorTypeThisFrame = InputMouseCursor.Default;
        public bool MouseCursorTypeReset = false;//internal flag to indicate cursor should be reset to default
        public Vector2I MouseClickCountPos;//used to check the mouse hasn't moved while double clicking
        public int MouseClickCountRaw = 0;//input click counter from form thread
        public int MouseClickCount = 0;//master click counter
        public float MouseClickCountTimer = 0;//timer for determining double+ clicks
        public float MouseDoubleClickTime = 0.5f;//TODO: make this use system setting


        public float ButtonTriggerThreshold = 0.5f;
        public List<InputBinding> Bindings = new List<InputBinding>();
        public Dictionary<string, bool> ButtonStates = new Dictionary<string, bool>();
        public Dictionary<string, bool> ButtonStatesPrev = new Dictionary<string, bool>();
        public Dictionary<string, float> AnalogStates = new Dictionary<string, float>();
        public Dictionary<string, float> AnalogStatesPrev = new Dictionary<string, float>();
        public Vector3 LookVector;
        public Vector3 MoveVector;
        public float ZoomValue;
        public delegate void InputButtonEventHandler(string id, bool pressed);
        public event InputButtonEventHandler OnButtonPressed;
        public event InputButtonEventHandler OnButtonReleased;



        public void Init(CodeXCore core)
        {
            InputBindings.InitDefault();

            Core = core;
            Controller = new Controller(UserIndex.One);
            if (!Controller.IsConnected)
            {
                var controllers = new[] { new Controller(UserIndex.Two), new Controller(UserIndex.Three), new Controller(UserIndex.Four) };
                foreach (var selectControler in controllers)
                {
                    if (selectControler.IsConnected)
                    {
                        Controller = selectControler;
                        ControllerState = Controller.GetState();
                        ControllerStatePrev = ControllerState;
                        break;
                    }
                }
            }
            else
            {
                ControllerState = Controller.GetState();
                ControllerStatePrev = ControllerState;
            }

        }

        public void Update(float elapsed)
        {

            XInputEnabled = (Controller != null) && (Controller.IsConnected);
            if (XInputEnabled)
            {
                ControllerStatePrev = ControllerState;
                ControllerState = Controller.GetState();
                MainAxesPrev = MainAxes;
                TriggersPrev = Triggers;
                MainAxes = ControllerMainAxes();
                Triggers = ControllerTriggers();
                LThumbX = MainAxes.X * LThumbSensitivity.GetFloat();
                LThumbY = MainAxes.Y * LThumbSensitivity.GetFloat();
                RThumbX = MainAxes.Z * RThumbSensitivity.GetFloat();
                RThumbY = MainAxes.W * RThumbSensitivity.GetFloat();
                LThumbY = LThumbInvert.GetBool() ? LThumbY : -LThumbY;
                RThumbY = RThumbInvert.GetBool() ? RThumbY : -RThumbY;
                LTrigger = Triggers.X;
                RTrigger = Triggers.Y;
                GamepadButtons = ControllerState.Gamepad.Buttons;
            }
            else
            {
                LThumbX = 0; 
                LThumbY = 0; 
                RThumbX = 0; 
                RThumbY = 0;
                LTrigger = 0; 
                RTrigger = 0;
                GamepadButtons = GamepadButtonFlags.None;
            }





            InputMouseButtons mcb, mcbp;
            bool mlb = false, mrb = false, mmb = false;
            lock (MouseControlSyncRoot)
            {
                if (MouseControlDisableThisFrame)
                {
                    MouseControlXDelta = 0;
                    MouseControlYDelta = 0;
                    MouseControlWheelDelta = 0;
                    MouseControlDisabledXDelta = MouseControlX;
                    MouseControlDisabledYDelta = MouseControlY;
                    MouseControlDisabledWheelDelta = MouseControlWheel;
                }
                else
                {
                    MouseControlXDelta = MouseControlX;
                    MouseControlYDelta = MouseControlY;
                    MouseControlWheelDelta = MouseControlWheel;
                    MouseControlDisabledXDelta = 0;
                    MouseControlDisabledYDelta = 0;
                    MouseControlDisabledWheelDelta = 0;
                }
                MouseControlDisabled = MouseControlDisableThisFrame;
                MouseControlDisableThisFrame = false;
                mcb = MouseControlButtons;
                mcbp = MouseControlButtonsPrev;
                mlb = ((mcb & InputMouseButtons.Left) > 0);
                mrb = ((mcb & InputMouseButtons.Right) > 0);
                mmb = ((mcb & InputMouseButtons.Middle) > 0);
                MouseControlLBJustPressed = mlb && ((mcbp & InputMouseButtons.Left) == 0);
                MouseControlRBJustPressed = mrb && ((mcbp & InputMouseButtons.Right) == 0);
                MouseControlMBJustPressed = mmb && ((mcbp & InputMouseButtons.Middle) == 0);
                MouseControlX = 0;
                MouseControlY = 0;
                MouseControlWheel = 0;
                MouseControlButtonsPrev = MouseControlButtons;
                //MouseControlButtons = MouseButtons.None;
                var sens = MouseSensitivity.GetFloat();
                var wsens = MouseWheelSensitivity.GetFloat();
                MouseControlXDeltaF = MouseControlXDelta * sens;
                MouseControlYDeltaF = MouseControlYDelta * sens;
                MouseControlXDeltaT = MouseControlXDeltaF;
                MouseControlYDeltaT = MouseControlYDeltaF;
                MouseControlWheelDeltaF = MouseControlWheelDelta * wsens;
                if (MouseControlLeftDragOnly && (mlb == false))
                {
                    MouseControlXDeltaT = 0;
                    MouseControlYDeltaT = 0;
                }
                MouseClickCountTimer += elapsed;
                if (MouseClickCountRaw > 0)
                {
                    if (MouseClickCount == 0)
                    {
                        MouseClickCountPos = MouseDownPoint;
                        MouseClickCountTimer = 0;
                    }
                    if (MouseClickCountTimer <= MouseDoubleClickTime)
                    {
                        if (MouseClickCountPos == MouseDownPoint)
                        {
                            MouseClickCount += MouseClickCountRaw;
                        }
                        else
                        {
                            MouseClickCount = 0;
                        }
                    }
                }
                else
                {
                    if (MouseClickCountTimer >= MouseDoubleClickTime)
                    {
                        MouseClickCount = 0;
                    }
                }
                MouseClickCountRaw = 0;
            }
            if (MouseCursorTypeThisFrame == InputMouseCursor.Default)
            {
                if (MouseCursorTypeReset)
                {
                    SetMouseCursorType(InputMouseCursor.Default);
                    MouseCursorTypeReset = false;
                }
            }
            else
            {
                MouseCursorTypeThisFrame = InputMouseCursor.Default;
                MouseCursorTypeReset = true;
            }


            KeyControlDisabled = KeyControlDisableThisFrame;
            if (KeyControlDisableThisFrame == false)
            {
                Buffer.BlockCopy(KeyStatesCur, 0, KeyStatesPrev, 0, 8192);
                Buffer.BlockCopy(KeyStates, 0, KeyStatesCur, 0, 8192);
            }
            else
            {
                Array.Clear(KeyStatesCur);
                KeyControlDisableThisFrame = false;
                AltPressed = false;
                CtrlPressed = false;
                ShiftPressed = false;
            }
            lock (KeyStrokesSyncRoot)
            {
                KeyModifiers = KeyModifiersRaw;
                KeyStrokes.Clear();
                KeyStrokes.AddRange(KeyStrokesRaw);
                KeyStrokesRaw.Clear();
            }





            lock (InputBindings.SyncRoot)
            {
                Bindings.Clear();
                foreach (var kvp in InputBindings.AllBindings)
                {
                    Bindings.Add(kvp.Value);
                }
            }

            for (int n = 0; n < Bindings.Count; n++)
            {
                var b = Bindings[n];
                var v = 0.0f;
                var keys = b.Keys;
                if (keys != null)
                {
                    for (int i = 0; i < keys.Length; i++)
                    {
                        var k = keys[i];
                        if (k == InputKeys.Control) { if (CtrlPressed) { v = 1.0f; break; } }
                        else if (k == InputKeys.Alt) { if (AltPressed) { v = 1.0f; break; } }
                        else if (k == InputKeys.Shift) { if (ShiftPressed) { v = 1.0f; break; } }
                        else if (IsKeyPressed(k)) { v = 1.0f; break; }
                    }
                }
                if ((b.MouseButtons & MouseControlButtons) != 0)
                {
                    v = 1.0f;
                }
                if ((b.GamepadButtons & GamepadButtons) != 0)
                {
                    v = 1.0f;
                }
                if (b.GamepadTimeIntegrate == true)
                {
                    v *= elapsed;//make sure to have consistent time integration behaviour with keys
                }
                var ma = b.MouseAxes;
                if (ma != InputMouseAxes.None)
                {
                    if ((ma & InputMouseAxes.PositiveX) != 0) v += Math.Max(0.0f, MouseControlXDeltaT);
                    if ((ma & InputMouseAxes.NegativeX) != 0) v += Math.Max(0.0f, -MouseControlXDeltaT);
                    if ((ma & InputMouseAxes.PositiveY) != 0) v += Math.Max(0.0f, MouseControlYDeltaT);
                    if ((ma & InputMouseAxes.NegativeY) != 0) v += Math.Max(0.0f, -MouseControlYDeltaT);
                    if ((ma & InputMouseAxes.WheelDown) != 0) v += Math.Max(0.0f, -MouseControlWheelDeltaF);
                    if ((ma & InputMouseAxes.WheelUp) != 0) v += Math.Max(0.0f, MouseControlWheelDeltaF);
                }
                var ga = b.GamepadAxes;
                if (ga != InputGamepadAxes.None)
                {
                    var si = b.GamepadTimeIntegrate ? elapsed : 1.0f;
                    if ((ga & InputGamepadAxes.LThumbPositiveX) != 0) v += Math.Max(0.0f, LThumbX * si);
                    if ((ga & InputGamepadAxes.LThumbNegativeX) != 0) v += Math.Max(0.0f, -LThumbX * si);
                    if ((ga & InputGamepadAxes.LThumbPositiveY) != 0) v += Math.Max(0.0f, LThumbY * si);
                    if ((ga & InputGamepadAxes.LThumbNegativeY) != 0) v += Math.Max(0.0f, -LThumbY * si);
                    if ((ga & InputGamepadAxes.RThumbPositiveX) != 0) v += Math.Max(0.0f, RThumbX * si);
                    if ((ga & InputGamepadAxes.RThumbNegativeX) != 0) v += Math.Max(0.0f, -RThumbX * si);
                    if ((ga & InputGamepadAxes.RThumbPositiveY) != 0) v += Math.Max(0.0f, RThumbY * si);
                    if ((ga & InputGamepadAxes.RThumbNegativeY) != 0) v += Math.Max(0.0f, -RThumbY * si);
                    if ((ga & InputGamepadAxes.LTrigger) != 0) v += Math.Max(0.0f, LTrigger * si);
                    if ((ga & InputGamepadAxes.RTrigger) != 0) v += Math.Max(0.0f, RTrigger * si);
                }
                AnalogStates.TryGetValue(b.ID, out var pa);
                AnalogStates[b.ID] = v;
                AnalogStatesPrev[b.ID] = pa;
                var cb = (v > ButtonTriggerThreshold);
                ButtonStates.TryGetValue(b.ID, out var pb);
                ButtonStates[b.ID] = cb;
                ButtonStatesPrev[b.ID] = pb;
                if ((OnButtonPressed != null) && (pb == false) && (cb == true))
                {
                    OnButtonPressed(b.ID, true);
                }
                if ((OnButtonReleased != null) && (pb == true) && (cb == false))
                {
                    OnButtonReleased(b.ID, false);
                }
            }

            var lv = Vector3.Zero;
            var mv = Vector3.Zero;
            var zv = 0.0f;
            var av = 0.0f;
            if (AnalogStates.TryGetValue("LookUp", out av)) lv.Y -= av;
            if (AnalogStates.TryGetValue("LookDown", out av)) lv.Y += av;
            if (AnalogStates.TryGetValue("LookLeft", out av)) lv.X -= av;
            if (AnalogStates.TryGetValue("LookRight", out av)) lv.X += av;
            if (AnalogStates.TryGetValue("RollLeft", out av)) lv.Z -= av;
            if (AnalogStates.TryGetValue("RollRight", out av)) lv.Z += av;
            if (AnalogStates.TryGetValue("MoveUp", out av)) mv.Z += av;
            if (AnalogStates.TryGetValue("MoveDown", out av)) mv.Z -= av;
            if (AnalogStates.TryGetValue("MoveLeft", out av)) mv.X -= av;
            if (AnalogStates.TryGetValue("MoveRight", out av)) mv.X += av;
            if (AnalogStates.TryGetValue("MoveForward", out av)) mv.Y += av;
            if (AnalogStates.TryGetValue("MoveBackward", out av)) mv.Y -= av;
            if (AnalogStates.TryGetValue("ZoomIn", out av)) zv -= av;
            if (AnalogStates.TryGetValue("ZoomOut", out av)) zv += av;
            MoveVector = mv;
            LookVector = lv;
            ZoomValue = zv * ZoomSpeed.GetFloat();
        }

        public float GetAnalogState(string id)
        {
            AnalogStates.TryGetValue(id, out var v);
            return v;
        }
        public bool IsButtonPressed(string id)
        {
            ButtonStates.TryGetValue(id, out var v);
            return v;
        }
        public bool IsButtonJustPressed(string id)
        {
            ButtonStates.TryGetValue(id, out var cv);
            ButtonStatesPrev.TryGetValue(id, out var pv);
            return cv && (pv == false);
        }
        public bool IsButtonJustReleased(string id)
        {
            ButtonStates.TryGetValue(id, out var cv);
            ButtonStatesPrev.TryGetValue(id, out var pv);
            return pv && (cv == false);
        }

        public bool KeyBindingMatch(InputKeys k, string id)
        {
            InputBinding b = null;
            lock (InputBindings.SyncRoot)
            {
                InputBindings.AllBindings.TryGetValue(id, out b);
            }
            var keys = b?.Keys;
            if (keys != null)
            {
                for (int i = 0; i < keys.Length; i++)
                {
                    if (keys[i] == k) return true;
                }
            }
            return false;
        }

        private Vector4 ControllerMainAxes()
        {
            var gp = ControllerState.Gamepad;
            var ldz = Gamepad.LeftThumbDeadZone;
            var rdz = Gamepad.RightThumbDeadZone;
            float ltnrng = -(short.MinValue + ldz);
            float ltprng = (short.MaxValue - ldz);
            float rtnrng = -(short.MinValue + rdz);
            float rtprng = (short.MaxValue - rdz);

            float lx = (gp.LeftThumbX < 0) ? Math.Min((gp.LeftThumbX + ldz) / ltnrng, 0) :
                       (gp.LeftThumbX > 0) ? Math.Max((gp.LeftThumbX - ldz) / ltprng, 0) : 0;
            float ly = (gp.LeftThumbY < 0) ? Math.Min((gp.LeftThumbY + ldz) / ltnrng, 0) :
                       (gp.LeftThumbY > 0) ? Math.Max((gp.LeftThumbY - ldz) / ltprng, 0) : 0;
            float rx = (gp.RightThumbX < 0) ? Math.Min((gp.RightThumbX + rdz) / rtnrng, 0) :
                       (gp.RightThumbX > 0) ? Math.Max((gp.RightThumbX - rdz) / rtprng, 0) : 0;
            float ry = (gp.RightThumbY < 0) ? Math.Min((gp.RightThumbY + rdz) / rtnrng, 0) :
                       (gp.RightThumbY > 0) ? Math.Max((gp.RightThumbY - rdz) / rtprng, 0) : 0;

            return new Vector4(lx, ly, rx, ry);
        }
        private Vector2 ControllerTriggers()
        {
            var gp = ControllerState.Gamepad;
            var tt = Gamepad.TriggerThreshold;
            float trng = byte.MaxValue - tt;
            float lt = Math.Max((gp.LeftTrigger - tt) / trng, 0);
            float rt = Math.Max((gp.RightTrigger - tt) / trng, 0);
            return new Vector2(lt, rt);
        }

        public bool IsControllerButtonPressed(GamepadButtonFlags b)
        {
            return ((ControllerState.Gamepad.Buttons & b) != 0);
        }
        public bool IsControllerButtonJustPressed(GamepadButtonFlags b)
        {
            return (((ControllerState.Gamepad.Buttons & b) != 0) && ((ControllerStatePrev.Gamepad.Buttons & b) == 0));
        }


        public bool IsKeyPressed(InputKeys k)
        {
            int idx = (((int)k) >> 6) & 1023;
            int bit = ((int)k) & 63;
            return BitUtil.IsBitSet(KeyStatesCur[idx], bit);
        }
        public bool IsKeyJustPressed(InputKeys k)
        {
            int idx = (((int)k) >> 6) & 1023;
            int bit = ((int)k) & 63;
            return BitUtil.IsBitSet(KeyStatesCur[idx], bit) && (BitUtil.IsBitSet(KeyStatesPrev[idx], bit) == false);
        }


        private void SetKeyState(InputKeys k, InputKeys modifiers, bool pressed)
        {
            AltPressed = (modifiers & InputKeys.Alt) > 0;
            CtrlPressed = (modifiers & InputKeys.Control) > 0;
            ShiftPressed = (modifiers & InputKeys.Shift) > 0;

            int idx = (((int)k) >> 6) & 1023;
            int bit = ((int)k) & 63;
            KeyStates[idx] = BitUtil.UpdateBit(KeyStates[idx], bit, pressed);

            lock (KeyStrokesSyncRoot)
            {
                KeyModifiersRaw = modifiers;
                KeyStrokesRaw.Add(new InputKeyStroke(k, modifiers, pressed));
            }
        }


        public void KeyPress(char c)
        {
            lock (KeyStrokesSyncRoot)
            {
                KeyStrokesRaw.Add(new InputKeyStroke(c, KeyModifiersRaw));
            }
        }
        public void KeyDown(InputKeys k, InputKeys modifiers)
        {
            SetKeyState(k, modifiers, true);
        }
        public void KeyUp(InputKeys k, InputKeys modifiers)
        {
            SetKeyState(k, modifiers, false);
        }
        public void KeyboardStop()
        {
            AltPressed = false;
            CtrlPressed = false;
            ShiftPressed = false;
            for (int i = 0; i < 1024; i++)
            {
                KeyStates[i] = 0;
                KeyStatesCur[i] = 0;
                KeyStatesPrev[i] = 0;
            }
            MoveVector = Vector3.Zero;
            LookVector = Vector3.Zero;
        }



        public void MouseReset(int x, int y)
        {
            lock (MouseControlSyncRoot)
            {
                MouseX = x;
                MouseY = y;
            }
        }
        public void MouseDown(int x, int y, InputMouseButtons b, InputKeys modifiers)
        {
            AltPressed = (modifiers & InputKeys.Alt) > 0;
            CtrlPressed = (modifiers & InputKeys.Control) > 0;
            ShiftPressed = (modifiers & InputKeys.Shift) > 0;

            lock (MouseControlSyncRoot)
            {
                switch (b)
                {
                    case InputMouseButtons.Left: MouseLButtonDown = true; break;
                    case InputMouseButtons.Right: MouseRButtonDown = true; break;
                    case InputMouseButtons.Middle: MouseMButtonDown = true; break;
                }

                MouseDownPoint = new Vector2I(x, y);
                if (MouseCursorVisible)
                {
                    MouseX = x; //to stop jumps happening on mousedown, sometimes the last MouseMove event was somewhere else... (eg after clicked a menu)
                    MouseY = y;
                    MouseLastPoint = MouseDownPoint;
                }

                MouseControlButtons |= b;
                MouseClickCountRaw++;
            }
        }
        public void MouseUp(int x, int y, InputMouseButtons b, InputKeys modifiers)
        {
            AltPressed = (modifiers & InputKeys.Alt) > 0;
            CtrlPressed = (modifiers & InputKeys.Control) > 0;
            ShiftPressed = (modifiers & InputKeys.Shift) > 0;

            lock (MouseControlSyncRoot)
            {
                switch (b)
                {
                    case InputMouseButtons.Left: MouseLButtonDown = false; break;
                    case InputMouseButtons.Right: MouseRButtonDown = false; break;
                    case InputMouseButtons.Middle: MouseMButtonDown = false; break;
                }

                if (MouseCursorVisible)
                {
                    MouseX = x;
                    MouseY = y;
                    MouseLastPoint = new Vector2I(x, y);
                }

                MouseControlButtons &= ~b;
            }

        }
        public void MouseMove(int x, int y, InputMouseButtons b, InputKeys modifiers)
        {
            AltPressed = (modifiers & InputKeys.Alt) > 0;
            CtrlPressed = (modifiers & InputKeys.Control) > 0;
            ShiftPressed = (modifiers & InputKeys.Shift) > 0;

            lock (MouseControlSyncRoot)
            {
                int dx = x - MouseX;
                int dy = y - MouseY;

                if (MouseInvert.GetBool())
                {
                    dy = -dy;
                }

                if (MouseCursorVisible)
                {
                    MouseX = x;
                    MouseY = y;
                    MouseLastPoint = new Vector2I(x, y);
                }

                MouseControlX += dx;
                MouseControlY += dy;
                //MouseControlButtons = e.Button;
            }
        }
        public void MouseWheel(int d)
        {
            if (d != 0)
            {
                lock (MouseControlSyncRoot)
                {
                    MouseControlWheel += d;
                }
            }
        }
        public void SetMouseCursorVisible(bool visible)
        {
            if (visible != MouseCursorVisible)
            {
                var f = Core.Form;
                if (f != null)
                {
                    f.SetCursorHidden(!visible);//this should end up calling the callback below
                }
            }
        }
        public void SetMouseCursorVisibleCallback(bool visible, int x, int y)
        {
            lock (MouseControlSyncRoot)
            {
                MouseCursorVisible = visible;
                MouseControlLeftDragOnly = visible;
                MouseX = x;
                MouseY = y;
                MouseLastPoint = new Vector2I(x, y);
            }
        }
        public void SetMouseCursorType(InputMouseCursor type)
        {
            if (type != MouseCursorType)
            {
                var f = Core.Form;
                if (f != null)
                {
                    f.SetCursorType(type);
                    MouseCursorType = type;
                }
            }
        }
        public void SetMouseCursorTypeThisFrame(InputMouseCursor type)
        {
            SetMouseCursorType(type);
            MouseCursorTypeThisFrame = type;
        }

    }


    public class InputBinding
    {
        public string ID;
        public string Name;
        public string Description;
        public InputKeys[] Keys;
        public InputMouseAxes MouseAxes;
        public InputMouseButtons MouseButtons;
        public GamepadButtonFlags GamepadButtons;
        public InputGamepadAxes GamepadAxes;
        public Setting Setting;
        public bool GamepadTimeIntegrate;//multiply gamepad input values by elapsed time, for eg rotating

        public string SettingValue
        {
            get
            {
                var sb = new StringBuilder();
                if (Keys != null)
                {
                    sb.Append("Keys: ");
                    for (var i = 0; i < Keys.Length; i++)
                    {
                        if (i != 0) sb.Append(" ");
                        sb.Append(Keys[i].ToString());
                    }
                }
                if (MouseAxes != InputMouseAxes.None)
                {
                    if (sb.Length > 0) sb.Append("; ");
                    sb.Append("MouseAxes: ");
                    sb.Append(MouseAxes.ToString());
                }
                if (MouseButtons != InputMouseButtons.None)
                {
                    if (sb.Length > 0) sb.Append("; ");
                    sb.Append("Mouse: ");
                    sb.Append(MouseButtons.ToString());
                }
                if (GamepadButtons != GamepadButtonFlags.None)
                {
                    if (sb.Length > 0) sb.Append("; ");
                    sb.Append("Gamepad: ");
                    sb.Append(GamepadButtons.ToString());
                }
                if (GamepadAxes != InputGamepadAxes.None)
                {
                    if (sb.Length > 0) sb.Append("; ");
                    sb.Append("GamepadAxes: ");
                    sb.Append(GamepadAxes.ToString());
                }
                return sb.ToString();
            }
            set
            {
                Keys = null;
                MouseButtons = InputMouseButtons.None;
                GamepadButtons = GamepadButtonFlags.None;
                if (string.IsNullOrEmpty(value)) return;
                var parts = value.Split(';');
                foreach (var part in parts)
                {
                    var tpart = part.Trim();
                    var kvp = tpart.Split(':');
                    if (kvp.Length != 2) continue;
                    var type = kvp[0].Trim();
                    var val = kvp[1].Trim();
                    if (type == "Keys")
                    {
                        Keys = GetKeysValue(val);
                    }
                    else if (type == "MouseAxes")
                    {
                        MouseAxes = Enum.Parse<InputMouseAxes>(val);
                    }
                    else if (type == "Mouse")
                    {
                        MouseButtons = Enum.Parse<InputMouseButtons>(val);
                    }
                    else if (type == "Gamepad")
                    {
                        GamepadButtons = Enum.Parse<GamepadButtonFlags>(val);
                    }
                    else if (type == "GamepadAxes")
                    {
                        GamepadAxes = Enum.Parse<InputGamepadAxes>(val);
                    }
                }
            }
        }

        public static string GetMouseAxesString(InputMouseAxes ma)
        {
            switch (ma)
            {
                case InputMouseAxes.None: return "None";
                case InputMouseAxes.NegativeX: return "-X";
                case InputMouseAxes.PositiveX: return "+X";
                case InputMouseAxes.NegativeY: return "-Y";
                case InputMouseAxes.PositiveY: return "+Y";
                case InputMouseAxes.WheelUp: return "Wheel Up";
                case InputMouseAxes.WheelDown: return "Wheel Down";
                default: return ma.ToString();
            }
        }
        public static string GetMouseButtonsString(InputMouseButtons mb)
        {
            switch (mb)
            {
                case InputMouseButtons.None: return "None";
                case InputMouseButtons.Left: return "Left Button";
                case InputMouseButtons.Right: return "Right Button";
                case InputMouseButtons.Middle: return "Middle Button";
                case InputMouseButtons.XButton1: return "XButton 1";
                case InputMouseButtons.XButton2: return "XButton 2";
                default: return mb.ToString();
            }
        }
        public static string GetKeysString(params InputKeys[] keys)
        {
            var sb = new StringBuilder();
            if (keys != null)
            {
                for (var i = 0; i < keys.Length; i++)
                {
                    if (i != 0) sb.Append(" ");
                    sb.Append(keys[i].ToString());
                }
            }
            return sb.ToString();
        }
        public static string GetGamepadAxesString(InputGamepadAxes ga)
        {
            switch (ga)
            {
                case InputGamepadAxes.None: return "None";
                case InputGamepadAxes.LThumbNegativeX: return "L Thumb -X";
                case InputGamepadAxes.LThumbPositiveX: return "L Thumb +X";
                case InputGamepadAxes.LThumbNegativeY: return "L Thumb -Y";
                case InputGamepadAxes.LThumbPositiveY: return "L Thumb +Y";
                case InputGamepadAxes.RThumbNegativeX: return "R Thumb -X";
                case InputGamepadAxes.RThumbPositiveX: return "R Thumb +X";
                case InputGamepadAxes.RThumbNegativeY: return "R Thumb -Y";
                case InputGamepadAxes.RThumbPositiveY: return "R Thumb +Y";
                case InputGamepadAxes.LTrigger: return "L Trigger";
                case InputGamepadAxes.RTrigger: return "R Trigger";
                default: return ga.ToString();
            }
        }
        public static string GetGamepadButtonsString(GamepadButtonFlags gb)
        {
            switch (gb)
            {
                case GamepadButtonFlags.None: return "None";
                case GamepadButtonFlags.DPadUp: return "D-Pad Up";
                case GamepadButtonFlags.DPadDown: return "D-Pad Down";
                case GamepadButtonFlags.DPadLeft: return "D-Pad Left";
                case GamepadButtonFlags.DPadRight: return "D-Pad Right";
                case GamepadButtonFlags.LeftThumb: return "Left Thumb";
                case GamepadButtonFlags.RightThumb: return "Right Thumb";
                case GamepadButtonFlags.LeftShoulder: return "Left Shoulder";
                case GamepadButtonFlags.RightShoulder: return "Right Shoulder";
                default: return gb.ToString();
            }
        }

        public static InputMouseAxes GetMouseAxesValue(string ma)
        {
            switch (ma)
            {
                case "None": return InputMouseAxes.None;
                case "-X": return InputMouseAxes.NegativeX;
                case "+X": return InputMouseAxes.PositiveX;
                case "-Y": return InputMouseAxes.NegativeY;
                case "+Y": return InputMouseAxes.PositiveY;
                case "Wheel Up": return InputMouseAxes.WheelUp;
                case "Wheel Down": return InputMouseAxes.WheelDown;
                default: return Enum.Parse<InputMouseAxes>(ma);
            }
        }
        public static InputMouseButtons GetMouseButtonsValue(string mb)
        {
            switch (mb)
            {
                case "None": return InputMouseButtons.None;
                case "Left Button": return InputMouseButtons.Left;
                case "Right Button": return InputMouseButtons.Right;
                case "Middle Button": return InputMouseButtons.Middle;
                case "XButton 1": return InputMouseButtons.XButton1;
                case "XButton 2": return InputMouseButtons.XButton2;
                default: return Enum.Parse<InputMouseButtons>(mb);
            }
        }
        public static InputKeys[] GetKeysValue(string str)
        {
            var kvals = str.Split(' ');
            var klist = new List<InputKeys>();
            foreach (var kval in kvals)
            {
                var tkval = kval.Trim();
                if (string.IsNullOrEmpty(tkval)) continue;
                if (Enum.TryParse<InputKeys>(tkval, true, out var k))
                {
                    klist.Add(k);
                }
            }
            return klist.ToArray();
        }
        public static InputGamepadAxes GetGamepadAxesValue(string ga)
        {
            switch (ga)
            {
                case "None": return InputGamepadAxes.None;
                case "L Thumb -X": return InputGamepadAxes.LThumbNegativeX;
                case "L Thumb +X": return InputGamepadAxes.LThumbPositiveX;
                case "L Thumb -Y": return InputGamepadAxes.LThumbNegativeY;
                case "L Thumb +Y": return InputGamepadAxes.LThumbPositiveY;
                case "R Thumb -X": return InputGamepadAxes.RThumbNegativeX;
                case "R Thumb +X": return InputGamepadAxes.RThumbPositiveX;
                case "R Thumb -Y": return InputGamepadAxes.RThumbNegativeY;
                case "R Thumb +Y": return InputGamepadAxes.RThumbPositiveY;
                case "L Trigger": return InputGamepadAxes.LTrigger;
                case "R Trigger": return InputGamepadAxes.RTrigger;
                default: return Enum.Parse<InputGamepadAxes>(ga);
            }
        }
        public static GamepadButtonFlags GetGamepadButtonsValue(string gb)
        {
            switch (gb)
            {
                case "None": return GamepadButtonFlags.None;
                case "D-Pad Up": return GamepadButtonFlags.DPadUp;
                case "D-Pad Down": return GamepadButtonFlags.DPadDown;
                case "D-Pad Left": return GamepadButtonFlags.DPadLeft;
                case "D-Pad Right": return GamepadButtonFlags.DPadRight;
                case "Left Thumb": return GamepadButtonFlags.LeftThumb;
                case "Right Thumb": return GamepadButtonFlags.RightThumb;
                case "Left Shoulder": return GamepadButtonFlags.LeftShoulder;
                case "Right Shoulder": return GamepadButtonFlags.RightShoulder;
                default: return Enum.Parse<GamepadButtonFlags>(gb);
            }
        }

        public static string[] MouseAxesOptions = { "None", "-X", "+X", "-Y", "+Y", "Wheel Up", "Wheel Down" };
        public static string[] MouseButtonsOptions = { "None", "Left Button", "Right Button", "Middle Button", "XButton 1", "XButton 2" };
        public static string[] KeysOptions;
        public static string[] GamepadAxesOptions = { "None", "L Thumb -X", "L Thumb +X", "L Thumb -Y", "L Thumb +Y", "R Thumb -X", "R Thumb +X", "R Thumb -Y", "R Thumb +Y", "L Trigger", "R Trigger" };
        public static string[] GamepadButtonsOptions = { "None", "A", "B", "X", "Y", "Start", "Back", "D-Pad Up", "D-Pad Down", "D-Pad Left", "D-Pad Right", "Left Thumb", "Right Thumb", "Left Shoulder", "Right Shoulder" };

        static InputBinding()
        {
            var keys = Enum.GetValues<InputKeys>();
            KeysOptions = new string[keys.Length + 1];
            KeysOptions[0] = "";
            for (int i = 0; i < keys.Length; i++)
            {
                KeysOptions[i + 1] = keys[i].ToString();
            }
        }


        public InputBinding(string id, string name, string desc, InputKeys[] defaultkeys, InputMouseButtons defaultmouse, GamepadButtonFlags defaultgamepad, InputMouseAxes defaultmouseax, InputGamepadAxes defaultgamepadax)
        {
            ID = id;
            Name = name;
            Description = desc;
            Keys = defaultkeys;
            MouseAxes = defaultmouseax;
            MouseButtons = defaultmouse;
            GamepadButtons = defaultgamepad;
            GamepadAxes = defaultgamepadax;
            Setting = Settings.Register("Input." + id, SettingType.String, SettingValue);
            SettingValue = Setting.GetString();//loads value from settings
        }

        public void UpdateSetting()
        {
            Setting.Set(SettingValue);
        }

        public void ResetToDefault()
        {
            Setting.Reset();
            SettingValue = Setting.GetString();
        }

        public override string ToString()
        {
            return base.ToString();
        }
    }

    public static class InputBindings
    {
        public static Dictionary<string, InputBinding> AllBindings = new Dictionary<string, InputBinding>();
        public static object SyncRoot = new object();

        public static InputBinding Register(string id, string name, string desc, InputMouseButtons mouse, GamepadButtonFlags gamepad, InputMouseAxes mouseax, InputGamepadAxes gamepadax, params InputKeys[] keys)
        {
            lock (SyncRoot)
            {
                if (AllBindings.TryGetValue(id, out InputBinding exbinding))
                {
                    return exbinding;
                }

                var binding = new InputBinding(id, name, desc, keys, mouse, gamepad, mouseax, gamepadax);

                AllBindings[id] = binding;

                return binding;
            }
        }
        public static InputBinding Register(string id, string name, string desc, InputMouseButtons mouse, params InputKeys[] keys)
        {
            return Register(id, name, desc, mouse, GamepadButtonFlags.None, InputMouseAxes.None, InputGamepadAxes.None, keys);
        }
        public static InputBinding Register(string id, string name, string desc, InputMouseButtons mouse, GamepadButtonFlags gamepad, params InputKeys[] keys)
        {
            return Register(id, name, desc, mouse, gamepad, InputMouseAxes.None, InputGamepadAxes.None, keys);
        }
        public static InputBinding Register(string id, string name, string desc, GamepadButtonFlags gamepad, params InputKeys[] keys)
        {
            return Register(id, name, desc, InputMouseButtons.None, gamepad, InputMouseAxes.None, InputGamepadAxes.None, keys);
        }
        public static InputBinding Register(string id, string name, string desc, params InputKeys[] keys)
        {
            return Register(id, name, desc, InputMouseButtons.None, GamepadButtonFlags.None, InputMouseAxes.None, InputGamepadAxes.None, keys);
        }
        public static InputBinding Register(string id, string name, string desc, InputMouseAxes mouseax, InputGamepadAxes gamepadax, params InputKeys[] keys)
        {
            return Register(id, name, desc, InputMouseButtons.None, GamepadButtonFlags.None, mouseax, gamepadax, keys);
        }
        public static InputBinding Register(string id, string name, string desc, InputMouseAxes mouseax, GamepadButtonFlags gamepad, params InputKeys[] keys)
        {
            return Register(id, name, desc, InputMouseButtons.None, gamepad, mouseax, InputGamepadAxes.None, keys);
        }
        public static InputBinding Register(string id, string name, string desc, InputGamepadAxes gamepadax, params InputKeys[] keys)
        {
            return Register(id, name, desc, InputMouseButtons.None, GamepadButtonFlags.None, InputMouseAxes.None, gamepadax, keys);
        }


        public static void InitDefault()
        {
            Register("LookUp", "Look Up", "Look Up", InputMouseAxes.NegativeY, InputGamepadAxes.RThumbNegativeY, InputKeys.Up).GamepadTimeIntegrate = true;
            Register("LookDown", "Look Down", "Look Down", InputMouseAxes.PositiveY, InputGamepadAxes.RThumbPositiveY, InputKeys.Down).GamepadTimeIntegrate = true;
            Register("LookLeft", "Look Left", "Look Left", InputMouseAxes.NegativeX, InputGamepadAxes.RThumbNegativeX, InputKeys.Left).GamepadTimeIntegrate = true;
            Register("LookRight", "Look Right", "Look Right", InputMouseAxes.PositiveX, InputGamepadAxes.RThumbPositiveX, InputKeys.Right).GamepadTimeIntegrate = true;
            Register("RollLeft", "Roll Left", "Roll Left", InputKeys.Q);
            Register("RollRight", "Roll Right", "Roll Right", InputKeys.E);
            Register("MoveUp", "Move Up", "Move Up", InputKeys.R);
            Register("MoveDown", "Move Down", "Move Down", InputKeys.F);
            Register("MoveLeft", "Move Left", "Move Left", InputGamepadAxes.LThumbNegativeX, InputKeys.A);
            Register("MoveRight", "Move Right", "Move Right", InputGamepadAxes.LThumbPositiveX, InputKeys.D);
            Register("MoveForward", "Move Forward", "Move Forward", InputGamepadAxes.LThumbNegativeY, InputKeys.W);
            Register("MoveBackward", "Move Backward", "Move Backward", InputGamepadAxes.LThumbPositiveY, InputKeys.S);
            Register("MoveBoost", "Move Boost", "Move Boost", GamepadButtonFlags.A, InputKeys.Shift);
            Register("MoveSlow", "Move Slow", "Move Slow", GamepadButtonFlags.LeftShoulder, InputKeys.Control);
            Register("ZoomIn", "Zoom In", "Zoom in and move slower", InputMouseAxes.WheelUp, GamepadButtonFlags.DPadUp, InputKeys.Z);
            Register("ZoomOut", "Zoom Out", "Zoom out and move faster", InputMouseAxes.WheelDown, GamepadButtonFlags.DPadDown, InputKeys.X);
            Register("Jump", "Jump", "Jump", GamepadButtonFlags.X, InputKeys.Space);
            Register("Aim", "Aim", "Aim", InputMouseButtons.Right, GamepadButtonFlags.LeftShoulder);
            Register("Fire", "Fire", "Fire", InputMouseButtons.Left, GamepadButtonFlags.RightShoulder);
            Register("Fire2", "Fire2", "Fire2", InputMouseButtons.Right);
            Register("Reload", "Reload", "Reload", GamepadButtonFlags.B, InputKeys.R);
            Register("Activate", "Activate", "Activate", GamepadButtonFlags.Y, InputKeys.E);
            Register("Activate2", "Activate2", "Activate2", GamepadButtonFlags.RightShoulder, InputKeys.F);
            Register("Accelerate", "Accelerate", "Accelerate", InputGamepadAxes.RTrigger, InputKeys.W);
            Register("Brake", "Brake", "Brake", InputGamepadAxes.LTrigger, InputKeys.S);
            Register("Back", "Back", "Back", InputMouseButtons.None, GamepadButtonFlags.Back, InputMouseAxes.None, InputGamepadAxes.LTrigger, InputKeys.Tab);
            Register("Slot1", "Slot1", "Slot1", GamepadButtonFlags.DPadLeft, InputKeys.D1);
            Register("Slot2", "Slot2", "Slot2", GamepadButtonFlags.B, InputKeys.D2);
            Register("Slot3", "Slot3", "Slot3", GamepadButtonFlags.DPadRight, InputKeys.D3);
            Register("Slot4", "Slot4", "Slot4", GamepadButtonFlags.DPadDown, InputKeys.D4);
            Register("ToggleConsole", "Toggle Console", "Show or hide the command console", InputKeys.Oemtilde);
            Register("ToggleToolbar", "Toggle Toolbar", "Show or hide the main toolbar", InputKeys.T);
            Register("ToggleStatus", "Toggle Status", "Show or hide the status bar", InputKeys.F1);
            Register("ToggleSelect", "Toggle Select", "Enable or disable object selection", InputKeys.C);
            Register("ToggleInfo", "Toggle Info", "Show or hide the information panel", InputKeys.I);
            Register("ToggleView", "Toggle View", "Enable or disable first person view", InputMouseButtons.Middle, GamepadButtonFlags.Start, InputKeys.P);
            Register("ToggleMouse", "Toggle Mouse", "Enable or disable the mouse cursor", InputKeys.Alt);
            Register("ToggleBuild", "Toggle Build", "Enable or disable the build system", GamepadButtonFlags.Back, InputKeys.B);
            Register("TogglePrefabs", "Toggle Prefabs", "Enable or disable the prefabs system", GamepadButtonFlags.None, InputKeys.G);
            Register("ToggleJetpack", "Toggle Jetpack", "Enable or disable player's jetpack", InputKeys.J);
            Register("ToggleLight", "Toggle Light", "Enable or disable player's light", GamepadButtonFlags.DPadRight, InputKeys.L);
            Register("ToggleUI", "Toggle UI", "Enable or disable player user interface", InputKeys.U);
            Register("UIClick", "UI Click", "Click", InputMouseButtons.Left);
            Register("UICancel", "UI Cancel", "Cancel", GamepadButtonFlags.B, InputKeys.Back);
            Register("UIActivate", "UI Activate", "Activate", GamepadButtonFlags.A, InputKeys.Enter);
            Register("UISecondary", "UI Secondary", "Secondary", InputMouseButtons.Right, GamepadButtonFlags.X, InputKeys.E);
            Register("UIScrollUp", "UI Scroll Up", "Scroll Up", InputKeys.PageUp);
            Register("UIScrollDown", "UI Scroll Down", "Scroll Down", InputKeys.PageDown);
            Register("UILeft", "UI Left", "Left", GamepadButtonFlags.DPadLeft, InputKeys.Left);
            Register("UIRight", "UI Right", "Right", GamepadButtonFlags.DPadRight, InputKeys.Right);
            Register("UIDown", "UI Down", "Down", GamepadButtonFlags.DPadDown, InputKeys.Down);
            Register("UIUp", "UI Up", "Up", GamepadButtonFlags.DPadUp, InputKeys.Up);

        }
    }



    public enum InputMouseCursor : int
    {
        Default = 0,
        Hand = 1,
        IBeam = 2,
        Cross = 3,
        SizeAll = 4,
        SizeNS = 5,
        SizeWE = 6,
        SizeNESW = 7,
        SizeNWSE = 8,
    }

    [Flags] public enum InputMouseButtons : int
    {
        //
        // Summary:
        //     No mouse button was pressed.
        None = 0,
        //
        // Summary:
        //     The left mouse button was pressed.
        Left = 1048576,
        //
        // Summary:
        //     The right mouse button was pressed.
        Right = 2097152,
        //
        // Summary:
        //     The middle mouse button was pressed.
        Middle = 4194304,
        //
        // Summary:
        //     The first XButton was pressed.
        XButton1 = 8388608,
        //
        // Summary:
        //     The second XButton was pressed.
        XButton2 = 16777216
    }

    [Flags] public enum InputMouseAxes : int
    {
        None = 0,
        NegativeX = 1,
        PositiveX = 2,
        NegativeY = 4,
        PositiveY = 8,
        WheelUp = 16,
        WheelDown = 32,
    }

    [Flags] public enum InputGamepadAxes : int
    {
        None = 0,
        LThumbNegativeX = 1,
        LThumbPositiveX = 2,
        LThumbNegativeY = 4,
        LThumbPositiveY = 8,
        RThumbNegativeX = 16,
        RThumbPositiveX = 32,
        RThumbNegativeY = 64,
        RThumbPositiveY = 128,
        LTrigger = 256,
        RTrigger = 512,
    }

    [Flags] public enum InputKeys : int
    {
        //
        // Summary:
        //     The bitmask to extract modifiers from a key value.
        Modifiers = -65536,
        //
        // Summary:
        //     No key pressed.
        None = 0,
        //
        // Summary:
        //     The left mouse button.
        LButton = 1,
        //
        // Summary:
        //     The right mouse button.
        RButton = 2,
        //
        // Summary:
        //     The CANCEL key.
        Cancel = 3,
        //
        // Summary:
        //     The middle mouse button (three-button mouse).
        MButton = 4,
        //
        // Summary:
        //     The first x mouse button (five-button mouse).
        XButton1 = 5,
        //
        // Summary:
        //     The second x mouse button (five-button mouse).
        XButton2 = 6,
        //
        // Summary:
        //     The BACKSPACE key.
        Back = 8,
        //
        // Summary:
        //     The TAB key.
        Tab = 9,
        //
        // Summary:
        //     The LINEFEED key.
        LineFeed = 10,
        //
        // Summary:
        //     The CLEAR key.
        Clear = 12,
        //
        // Summary:
        //     The RETURN key.
        Return = 13,
        //
        // Summary:
        //     The ENTER key.
        Enter = 13,
        //
        // Summary:
        //     The SHIFT key.
        ShiftKey = 16,
        //
        // Summary:
        //     The CTRL key.
        ControlKey = 17,
        //
        // Summary:
        //     The ALT key.
        Menu = 18,
        //
        // Summary:
        //     The PAUSE key.
        Pause = 19,
        //
        // Summary:
        //     The CAPS LOCK key.
        Capital = 20,
        //
        // Summary:
        //     The CAPS LOCK key.
        CapsLock = 20,
        //
        // Summary:
        //     The IME Kana mode key.
        KanaMode = 21,
        //
        // Summary:
        //     The IME Hanguel mode key. (maintained for compatibility; use HangulMode)
        HanguelMode = 21,
        //
        // Summary:
        //     The IME Hangul mode key.
        HangulMode = 21,
        //
        // Summary:
        //     The IME Junja mode key.
        JunjaMode = 23,
        //
        // Summary:
        //     The IME final mode key.
        FinalMode = 24,
        //
        // Summary:
        //     The IME Hanja mode key.
        HanjaMode = 25,
        //
        // Summary:
        //     The IME Kanji mode key.
        KanjiMode = 25,
        //
        // Summary:
        //     The ESC key.
        Escape = 27,
        //
        // Summary:
        //     The IME convert key.
        IMEConvert = 28,
        //
        // Summary:
        //     The IME nonconvert key.
        IMENonconvert = 29,
        //
        // Summary:
        //     The IME accept key, replaces System.Windows.Forms.Keys.IMEAceept.
        IMEAccept = 30,
        //
        // Summary:
        //     The IME accept key. Obsolete, use System.Windows.Forms.Keys.IMEAccept instead.
        IMEAceept = 30,
        //
        // Summary:
        //     The IME mode change key.
        IMEModeChange = 31,
        //
        // Summary:
        //     The SPACEBAR key.
        Space = 32,
        //
        // Summary:
        //     The PAGE UP key.
        Prior = 33,
        //
        // Summary:
        //     The PAGE UP key.
        PageUp = 33,
        //
        // Summary:
        //     The PAGE DOWN key.
        Next = 34,
        //
        // Summary:
        //     The PAGE DOWN key.
        PageDown = 34,
        //
        // Summary:
        //     The END key.
        End = 35,
        //
        // Summary:
        //     The HOME key.
        Home = 36,
        //
        // Summary:
        //     The LEFT ARROW key.
        Left = 37,
        //
        // Summary:
        //     The UP ARROW key.
        Up = 38,
        //
        // Summary:
        //     The RIGHT ARROW key.
        Right = 39,
        //
        // Summary:
        //     The DOWN ARROW key.
        Down = 40,
        //
        // Summary:
        //     The SELECT key.
        Select = 41,
        //
        // Summary:
        //     The PRINT key.
        Print = 42,
        //
        // Summary:
        //     The EXECUTE key.
        Execute = 43,
        //
        // Summary:
        //     The PRINT SCREEN key.
        Snapshot = 44,
        //
        // Summary:
        //     The PRINT SCREEN key.
        PrintScreen = 44,
        //
        // Summary:
        //     The INS key.
        Insert = 45,
        //
        // Summary:
        //     The DEL key.
        Delete = 46,
        //
        // Summary:
        //     The HELP key.
        Help = 47,
        //
        // Summary:
        //     The 0 key.
        D0 = 48,
        //
        // Summary:
        //     The 1 key.
        D1 = 49,
        //
        // Summary:
        //     The 2 key.
        D2 = 50,
        //
        // Summary:
        //     The 3 key.
        D3 = 51,
        //
        // Summary:
        //     The 4 key.
        D4 = 52,
        //
        // Summary:
        //     The 5 key.
        D5 = 53,
        //
        // Summary:
        //     The 6 key.
        D6 = 54,
        //
        // Summary:
        //     The 7 key.
        D7 = 55,
        //
        // Summary:
        //     The 8 key.
        D8 = 56,
        //
        // Summary:
        //     The 9 key.
        D9 = 57,
        //
        // Summary:
        //     The A key.
        A = 65,
        //
        // Summary:
        //     The B key.
        B = 66,
        //
        // Summary:
        //     The C key.
        C = 67,
        //
        // Summary:
        //     The D key.
        D = 68,
        //
        // Summary:
        //     The E key.
        E = 69,
        //
        // Summary:
        //     The F key.
        F = 70,
        //
        // Summary:
        //     The G key.
        G = 71,
        //
        // Summary:
        //     The H key.
        H = 72,
        //
        // Summary:
        //     The I key.
        I = 73,
        //
        // Summary:
        //     The J key.
        J = 74,
        //
        // Summary:
        //     The K key.
        K = 75,
        //
        // Summary:
        //     The L key.
        L = 76,
        //
        // Summary:
        //     The M key.
        M = 77,
        //
        // Summary:
        //     The N key.
        N = 78,
        //
        // Summary:
        //     The O key.
        O = 79,
        //
        // Summary:
        //     The P key.
        P = 80,
        //
        // Summary:
        //     The Q key.
        Q = 81,
        //
        // Summary:
        //     The R key.
        R = 82,
        //
        // Summary:
        //     The S key.
        S = 83,
        //
        // Summary:
        //     The T key.
        T = 84,
        //
        // Summary:
        //     The U key.
        U = 85,
        //
        // Summary:
        //     The V key.
        V = 86,
        //
        // Summary:
        //     The W key.
        W = 87,
        //
        // Summary:
        //     The X key.
        X = 88,
        //
        // Summary:
        //     The Y key.
        Y = 89,
        //
        // Summary:
        //     The Z key.
        Z = 90,
        //
        // Summary:
        //     The left Windows logo key (Microsoft Natural Keyboard).
        LWin = 91,
        //
        // Summary:
        //     The right Windows logo key (Microsoft Natural Keyboard).
        RWin = 92,
        //
        // Summary:
        //     The application key (Microsoft Natural Keyboard).
        Apps = 93,
        //
        // Summary:
        //     The computer sleep key.
        Sleep = 95,
        //
        // Summary:
        //     The 0 key on the numeric keypad.
        NumPad0 = 96,
        //
        // Summary:
        //     The 1 key on the numeric keypad.
        NumPad1 = 97,
        //
        // Summary:
        //     The 2 key on the numeric keypad.
        NumPad2 = 98,
        //
        // Summary:
        //     The 3 key on the numeric keypad.
        NumPad3 = 99,
        //
        // Summary:
        //     The 4 key on the numeric keypad.
        NumPad4 = 100,
        //
        // Summary:
        //     The 5 key on the numeric keypad.
        NumPad5 = 101,
        //
        // Summary:
        //     The 6 key on the numeric keypad.
        NumPad6 = 102,
        //
        // Summary:
        //     The 7 key on the numeric keypad.
        NumPad7 = 103,
        //
        // Summary:
        //     The 8 key on the numeric keypad.
        NumPad8 = 104,
        //
        // Summary:
        //     The 9 key on the numeric keypad.
        NumPad9 = 105,
        //
        // Summary:
        //     The multiply key.
        Multiply = 106,
        //
        // Summary:
        //     The add key.
        Add = 107,
        //
        // Summary:
        //     The separator key.
        Separator = 108,
        //
        // Summary:
        //     The subtract key.
        Subtract = 109,
        //
        // Summary:
        //     The decimal key.
        Decimal = 110,
        //
        // Summary:
        //     The divide key.
        Divide = 111,
        //
        // Summary:
        //     The F1 key.
        F1 = 112,
        //
        // Summary:
        //     The F2 key.
        F2 = 113,
        //
        // Summary:
        //     The F3 key.
        F3 = 114,
        //
        // Summary:
        //     The F4 key.
        F4 = 115,
        //
        // Summary:
        //     The F5 key.
        F5 = 116,
        //
        // Summary:
        //     The F6 key.
        F6 = 117,
        //
        // Summary:
        //     The F7 key.
        F7 = 118,
        //
        // Summary:
        //     The F8 key.
        F8 = 119,
        //
        // Summary:
        //     The F9 key.
        F9 = 120,
        //
        // Summary:
        //     The F10 key.
        F10 = 121,
        //
        // Summary:
        //     The F11 key.
        F11 = 122,
        //
        // Summary:
        //     The F12 key.
        F12 = 123,
        //
        // Summary:
        //     The F13 key.
        F13 = 124,
        //
        // Summary:
        //     The F14 key.
        F14 = 125,
        //
        // Summary:
        //     The F15 key.
        F15 = 126,
        //
        // Summary:
        //     The F16 key.
        F16 = 127,
        //
        // Summary:
        //     The F17 key.
        F17 = 128,
        //
        // Summary:
        //     The F18 key.
        F18 = 129,
        //
        // Summary:
        //     The F19 key.
        F19 = 130,
        //
        // Summary:
        //     The F20 key.
        F20 = 131,
        //
        // Summary:
        //     The F21 key.
        F21 = 132,
        //
        // Summary:
        //     The F22 key.
        F22 = 133,
        //
        // Summary:
        //     The F23 key.
        F23 = 134,
        //
        // Summary:
        //     The F24 key.
        F24 = 135,
        //
        // Summary:
        //     The NUM LOCK key.
        NumLock = 144,
        //
        // Summary:
        //     The SCROLL LOCK key.
        Scroll = 145,
        //
        // Summary:
        //     The left SHIFT key.
        LShiftKey = 160,
        //
        // Summary:
        //     The right SHIFT key.
        RShiftKey = 161,
        //
        // Summary:
        //     The left CTRL key.
        LControlKey = 162,
        //
        // Summary:
        //     The right CTRL key.
        RControlKey = 163,
        //
        // Summary:
        //     The left ALT key.
        LMenu = 164,
        //
        // Summary:
        //     The right ALT key.
        RMenu = 165,
        //
        // Summary:
        //     The browser back key (Windows 2000 or later).
        BrowserBack = 166,
        //
        // Summary:
        //     The browser forward key (Windows 2000 or later).
        BrowserForward = 167,
        //
        // Summary:
        //     The browser refresh key (Windows 2000 or later).
        BrowserRefresh = 168,
        //
        // Summary:
        //     The browser stop key (Windows 2000 or later).
        BrowserStop = 169,
        //
        // Summary:
        //     The browser search key (Windows 2000 or later).
        BrowserSearch = 170,
        //
        // Summary:
        //     The browser favorites key (Windows 2000 or later).
        BrowserFavorites = 171,
        //
        // Summary:
        //     The browser home key (Windows 2000 or later).
        BrowserHome = 172,
        //
        // Summary:
        //     The volume mute key (Windows 2000 or later).
        VolumeMute = 173,
        //
        // Summary:
        //     The volume down key (Windows 2000 or later).
        VolumeDown = 174,
        //
        // Summary:
        //     The volume up key (Windows 2000 or later).
        VolumeUp = 175,
        //
        // Summary:
        //     The media next track key (Windows 2000 or later).
        MediaNextTrack = 176,
        //
        // Summary:
        //     The media previous track key (Windows 2000 or later).
        MediaPreviousTrack = 177,
        //
        // Summary:
        //     The media Stop key (Windows 2000 or later).
        MediaStop = 178,
        //
        // Summary:
        //     The media play pause key (Windows 2000 or later).
        MediaPlayPause = 179,
        //
        // Summary:
        //     The launch mail key (Windows 2000 or later).
        LaunchMail = 180,
        //
        // Summary:
        //     The select media key (Windows 2000 or later).
        SelectMedia = 181,
        //
        // Summary:
        //     The start application one key (Windows 2000 or later).
        LaunchApplication1 = 182,
        //
        // Summary:
        //     The start application two key (Windows 2000 or later).
        LaunchApplication2 = 183,
        //
        // Summary:
        //     The OEM Semicolon key on a US standard keyboard (Windows 2000 or later).
        OemSemicolon = 186,
        //
        // Summary:
        //     The OEM 1 key.
        Oem1 = 186,
        //
        // Summary:
        //     The OEM plus key on any country/region keyboard (Windows 2000 or later).
        Oemplus = 187,
        //
        // Summary:
        //     The OEM comma key on any country/region keyboard (Windows 2000 or later).
        Oemcomma = 188,
        //
        // Summary:
        //     The OEM minus key on any country/region keyboard (Windows 2000 or later).
        OemMinus = 189,
        //
        // Summary:
        //     The OEM period key on any country/region keyboard (Windows 2000 or later).
        OemPeriod = 190,
        //
        // Summary:
        //     The OEM question mark key on a US standard keyboard (Windows 2000 or later).
        OemQuestion = 191,
        //
        // Summary:
        //     The OEM 2 key.
        Oem2 = 191,
        //
        // Summary:
        //     The OEM tilde key on a US standard keyboard (Windows 2000 or later).
        Oemtilde = 192,
        //
        // Summary:
        //     The OEM 3 key.
        Oem3 = 192,
        //
        // Summary:
        //     The OEM open bracket key on a US standard keyboard (Windows 2000 or later).
        OemOpenBrackets = 219,
        //
        // Summary:
        //     The OEM 4 key.
        Oem4 = 219,
        //
        // Summary:
        //     The OEM pipe key on a US standard keyboard (Windows 2000 or later).
        OemPipe = 220,
        //
        // Summary:
        //     The OEM 5 key.
        Oem5 = 220,
        //
        // Summary:
        //     The OEM close bracket key on a US standard keyboard (Windows 2000 or later).
        OemCloseBrackets = 221,
        //
        // Summary:
        //     The OEM 6 key.
        Oem6 = 221,
        //
        // Summary:
        //     The OEM singled/double quote key on a US standard keyboard (Windows 2000 or later).
        OemQuotes = 222,
        //
        // Summary:
        //     The OEM 7 key.
        Oem7 = 222,
        //
        // Summary:
        //     The OEM 8 key.
        Oem8 = 223,
        //
        // Summary:
        //     The OEM angle bracket or backslash key on the RT 102 key keyboard (Windows 2000
        //     or later).
        OemBackslash = 226,
        //
        // Summary:
        //     The OEM 102 key.
        Oem102 = 226,
        //
        // Summary:
        //     The PROCESS KEY key.
        ProcessKey = 229,
        //
        // Summary:
        //     Used to pass Unicode characters as if they were keystrokes. The Packet key value
        //     is the low word of a 32-bit virtual-key value used for non-keyboard input methods.
        Packet = 231,
        //
        // Summary:
        //     The ATTN key.
        Attn = 246,
        //
        // Summary:
        //     The CRSEL key.
        Crsel = 247,
        //
        // Summary:
        //     The EXSEL key.
        Exsel = 248,
        //
        // Summary:
        //     The ERASE EOF key.
        EraseEof = 249,
        //
        // Summary:
        //     The PLAY key.
        Play = 250,
        //
        // Summary:
        //     The ZOOM key.
        Zoom = 251,
        //
        // Summary:
        //     A constant reserved for future use.
        NoName = 252,
        //
        // Summary:
        //     The PA1 key.
        Pa1 = 253,
        //
        // Summary:
        //     The CLEAR key.
        OemClear = 254,
        //
        // Summary:
        //     The bitmask to extract a key code from a key value.
        KeyCode = 65535,
        //
        // Summary:
        //     The SHIFT modifier key.
        Shift = 65536,
        //
        // Summary:
        //     The CTRL modifier key.
        Control = 131072,
        //
        // Summary:
        //     The ALT modifier key.
        Alt = 262144
    }

    public struct InputKeyStroke
    {
        public InputKeys Key;
        public InputKeys Modifier;
        public bool Pressed;
        public char Char;//nonzero for a KeyPress typing event
        public InputKeyStroke(char c, InputKeys m)
        {
            Key = InputKeys.None;
            Modifier = m;
            Pressed = false;
            Char = c;
        }
        public InputKeyStroke(InputKeys k, InputKeys m, bool p)
        {
            Key = k;
            Modifier = m;
            Pressed = p;
            Char = '\0';
        }
        public override string ToString()
        {
            if (Char != 0) return Char.ToString();
            return $"{Key} {(Pressed ? "Down" : "Up")}";
        }
    }
}
