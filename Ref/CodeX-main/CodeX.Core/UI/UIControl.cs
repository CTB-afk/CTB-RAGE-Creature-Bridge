using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace CodeX.Core.UI
{
    public class UIControl
    {
        public UICanvas Canvas;
        public UIControl Parent;
        public List<UIControl> Children;//use in main thread
        public UIControl[] ChildrenArr;//used by shader
        public Matrix4x4 Transform = Matrix4x4.Identity;
        public Matrix4x4 TransformInv = Matrix4x4.Identity;
        public bool UseTransform;
        public Vector3 Position;//top left front corner
        public Vector3 Size;
        public Vector3 DesignPosition;
        public Vector3 DesignSize;
        public UIAnchor Anchor = UIAnchor.None;
        public bool ClipChildren;//whether to use scissor when drawing children
        public bool ClipMouse = true;//whether to check bounds when doing mouse test
        public bool UseRounding = true;//snap position to whole pixels
        public UITextureMode TextureMode;
        public Texture Texture;
        public Vector4 TextureUVOffsetScale = new Vector4(0, 0, 1, 1);//can be animated
        public Vector2 TextureThreshMinMax = new Vector2(0.4f, 0.6f);//for distance field mode
        public ColourF ForeColour;
        public ColourF BackColour;
        public ColourF GradColourX;
        public ColourF GradColourY;
        public bool NeedsChildrenArrUpdate;//flagged when children are added/removed, controls updating ChildrenArr
        public bool NeedsChildChildrenArrUpdate;//flagged when any child has children added/removed
        public bool NeedsUpdate;//whether or not to call Update() for this control
        public bool NeedsRenderSync;//whether or not to call RenderThreadSync() for this control
        public bool DrawBacking;// => (Texture != null) || (BackColour.Alpha != 0);
        public bool Visible = true;//whether or not to render this control and children
        public bool Hovered;//whether or not the mouse/cursor is over this control
        public bool Pressed;//whether or not the activate button is held down on this control
        public bool Focused;//whether or not this control has the input focus
        public bool CanFocus;//whether or not this control accepts focus
        public bool CanScroll;//whether or not this control accepts scrolling input
        public bool BringToFrontOnFocus;//whether or not to bring this control to the front when focused
        public Vector3 Offset;//animation offset position (also affects children)
        public float Alpha = 1.0f;//animation master alpha fade (also affects children)
        public UIAnim[] Anims;
        public bool CanDrag;//whether or not this control can be dragged
        public bool Dragging;//whether or not the control is currently being dragged
        public bool DragNoLimit;//whether or not to limit the dragging to the parent area
        public Vector3 DragPosition;//target position for this control for dragging
        public InputMouseCursor MouseCursor;//mouse cursor to use when hovering this control
        public bool CaptureKeyStrokes;//whether or not to handle keyboard events and block them from the game input
        public bool Loaded;//whether or not Load has been called on this control yet
        public bool SortChildrenByOrder;//if true, Children list will get sorted by SortOrder (ascending)
        public int SortOrder;//for use with SortChildrenByOrder
        public object Tag;//for custom use.
        public string ID;//optional

        public delegate void UIControlEventHandler(UIControl control);
        public delegate void UIControlMouseHandler(UIControl control, int button, int clicks);
        public delegate void UIControlClickHandler(UIControl control, int button);
        public delegate void UIControlScrollHandler(UIControl control, float value);
        public delegate void UIControlKeyHandler(UIControl control, in InputKeyStroke key);
        public event UIControlEventHandler OnLoad;
        public event UIControlMouseHandler OnMouseDown;
        public event UIControlMouseHandler OnMouseUp;
        public event UIControlClickHandler OnClick;
        public event UIControlScrollHandler OnScroll;
        public event UIControlEventHandler OnDragBegin;
        public event UIControlEventHandler OnDragEnd;
        public event UIControlKeyHandler OnKeyStroke;
        public event UIControlEventHandler OnAddedToParent;
        public event UIControlEventHandler OnRemovedFromParent;


        public void SetPosition(Vector3 position)
        {
            if (UseRounding)
            {
                position = position.Round();
            }
            if (Position != position)
            {
                Position = position;
            }
        }
        public void SetSize(Vector3 size)
        {
            if (UseRounding)
            {
                size = size.Round();
            }
            if (Size != size)
            {
                Size = size;
                AnchorChildren();
            }
        }
        public void SetDesignPosition(float x, float y, float z = -0.001f)
        {
            SetDesignPosition(new Vector3(x, y, z));
        }
        public void SetDesignPosition(Vector3 position)
        {
            if (UseRounding)
            {
                position = position.Round();
            }
            DesignPosition = position;
            Position = position;
        }
        public void SetDesignSize(float x, float y, float z = 0.0f)
        {
            SetDesignSize(new Vector3(x, y, z));
        }
        public void SetDesignSize(Vector3 size)
        {
            if (UseRounding)
            {
                size = size.Round();
            }
            DesignSize = size;
            SetSize(size);
        }
        public void SetTransform(in Matrix4x4 t)
        {
            Transform = t;
            TransformInv = Matrix4x4Ext.Invert(t);
            UseTransform = true;
        }
        public void SetRotationRad(float angle, in Vector2 rotationCenter)
        {
            if (angle == 0)
            {
                SetTransform(Matrix4x4.Identity);
                UseTransform = false;
            }
            else
            {
                var offset = new Vector3(rotationCenter, 0);
                var tmat = Matrix4x4.CreateTranslation(-offset);
                tmat = tmat * Matrix4x4.CreateRotationZ(angle);
                tmat = tmat * Matrix4x4.CreateTranslation(offset);
                SetTransform(tmat);
            }
        }
        public void SetRotationDeg(float angle, in Vector2 rotationCenter)
        {
            SetRotationRad(FloatUtil.DegToRad(angle), rotationCenter);
        }
        public void SetNeedsChildrenArrUpdate()
        {
            if (NeedsChildrenArrUpdate) return;
            NeedsChildrenArrUpdate = true;
            Parent?.SetNeedsChildChildrenUpdate();
        }
        public void SetNeedsChildChildrenUpdate()
        {
            if (NeedsChildChildrenArrUpdate) return;
            NeedsChildChildrenArrUpdate = true;
            var p = Parent;
            while (p != null)
            {
                if (p.NeedsChildChildrenArrUpdate) break;
                p.NeedsChildChildrenArrUpdate = true;
                p = p.Parent;
            }
        }
        public void SetNeedsRenderSync(bool needsRenderSync)
        {
            NeedsRenderSync = needsRenderSync;
            if (needsRenderSync == true)
            {
                var p = Parent;
                while (p != null)
                {
                    if (p.NeedsRenderSync) break;
                    p.NeedsRenderSync = true;
                    p = p.Parent;
                }
            }
        }
        public void SetNeedsUpdate(bool needsUpdate)
        {
            NeedsUpdate = needsUpdate;
            if (needsUpdate == true)
            {
                var p = Parent;
                while (p != null)
                {
                    if (p.NeedsUpdate) break;
                    p.NeedsUpdate = true;
                    p = p.Parent;
                }
            }
        }
        public void SetAnims(params UIAnim[] anims)
        {
            Anims = anims;
            if (anims != null)
            {
                SetNeedsRenderSync(true);
            }
        }
        public void AddAnims(params UIAnim[] anims)
        {
            if (Anims == null)
            {
                SetAnims(anims);
            }
            else
            {
                var newanims = new UIAnim[Anims.Length + anims.Length];
                Array.Copy(Anims, newanims, Anims.Length);
                Array.Copy(anims, 0, newanims, Anims.Length, anims.Length);
                SetAnims(newanims);
            }
        }
        public void SetFocusedBubble(bool focused)
        {
            //bubble event for focus being sent to a control
            Focused = focused;
            if (Parent != null)
            {
                Parent.SetFocusedBubble(focused);
            }
            if (Focused && BringToFrontOnFocus)
            {
                BringToFront();
            }
        }
        private void SetCanvas(UICanvas canvas)
        {
            //only for internal use by Add()
            Canvas = canvas;
            if (Children != null)
            {
                for (int i = 0; i < Children.Count; i++)
                {
                    Children[i].SetCanvas(canvas);
                }
            }
            if (Loaded == false)
            {
                Load();
                Loaded = true;
            }
        }

        public void Add(UIControl child)
        {
            if (child == null) return;
            if (Children == null) Children = new List<UIControl>();
            child.Parent = this;
            child.SetCanvas(Canvas);
            AnchorChild(child);
            Children.Add(child);
            SetNeedsChildrenArrUpdate();
            if (child.NeedsChildrenArrUpdate || child.NeedsChildChildrenArrUpdate) SetNeedsChildChildrenUpdate();
            if (child.NeedsUpdate) SetNeedsUpdate(true);
            if (child.NeedsRenderSync) SetNeedsRenderSync(true);
            if (child.OnAddedToParent != null) child.OnAddedToParent(this);
        }
        public void Add(IEnumerable<UIControl> children)
        {
            if (children == null) return;
            foreach (var child in children)
            {
                Add(child);
            }
        }
        public void Remove(UIControl child)
        {
            if (child == null) return;
            if (Children == null) return;
            Children.Remove(child);
            child.Unload();
            child.Parent = null;
            SetNeedsChildrenArrUpdate();
            if (child.OnRemovedFromParent != null) child.OnRemovedFromParent(this);
        }
        public void Remove(IEnumerable<UIControl> children)
        {
            if (children == null) return;
            foreach (var child in children)
            {
                Remove(child);
            }
        }
        public void ClearChildren()
        {
            if (Children == null) return;
            for (int i = 0; i < Children.Count; i++)
            {
                var child = Children[i];
                child.Unload();
                child.Parent = null;
            }
            Children.Clear();
            SetNeedsChildrenArrUpdate();
        }
        public void RecurseUpdateChildrenArr()
        {
            if (NeedsChildrenArrUpdate)
            {
                if (SortChildrenByOrder && (Children != null))
                {
                    Children.Sort((a, b) => a.SortOrder.CompareTo(b.SortOrder));
                }
                ChildrenArr = ((Children != null) && (Children.Count > 0)) ? Children.ToArray() : null;
                NeedsChildrenArrUpdate = false;
            }
            if (NeedsChildChildrenArrUpdate)
            {
                if (Children != null)
                {
                    for (int i = 0; i < Children.Count; i++)
                    {
                        Children[i].RecurseUpdateChildrenArr();
                    }
                }
                NeedsChildChildrenArrUpdate = false;
            }
        }

        public Vector3 ClientToCanvas(in Vector3 p)
        {
            var r = p;
            var c = this;
            while (c != null)
            {
                if (c.UseTransform)
                {
                    r = c.Transform.MultiplyW(r);
                }
                r = r + c.Position;
                c = c.Parent;
            }
            return r;
        }
        public Vector3 CanvasToClient(in Vector3 p)
        {
            var r = p;
            if (Parent != null)
            {
                r = Parent.CanvasToClient(r);
            }
            r = r - Position;
            if (UseTransform)
            {
                r = TransformInv.MultiplyW(r);
            }
            return r;
        }


        public virtual void Update()
        {
            if (Children != null)
            {
                for (int i = 0; i < Children.Count; i++)
                {
                    var c = Children[i];
                    if (c.NeedsUpdate)
                    {
                        c.Update();
                    }
                }
            }
        }

        public virtual void RenderThreadSync()
        {
            if (CanDrag && Dragging)
            {
                if (Position != DragPosition)
                {
                    Position = DragPosition;
                    UpdateDesignPosition();
                }
            }
            if (Anims != null)
            {
                for (int i = 0; i < Anims.Length; i++)
                {
                    Anims[i].Update();
                }
            }
            if (Children != null)
            {
                for (int i = 0; i < Children.Count; i++)
                {
                    var c = Children[i];
                    if (c.NeedsRenderSync)
                    {
                        c.RenderThreadSync();
                    }
                }
            }
        }


        public virtual void Load()//this will get called after this control is added to a canvas for the first time.
        {
            if (OnLoad != null) OnLoad(this);
        }
        public virtual void Unload()//this will get called when this control is removed from the parent
        {
            Canvas = null;
            if (Children != null)
            {
                for (int i = 0; i < Children.Count; i++)
                {
                    Children[i].Unload();
                }
            }
        }
        public virtual void MouseDown(int button, int clicks)
        {
            if (OnMouseDown != null) OnMouseDown(this, button, clicks);
        }
        public virtual void MouseUp(int button, int clicks)
        {
            if (OnMouseUp != null) OnMouseUp(this, button, clicks);
        }
        public virtual void Click(int button) //for subclasses that need to handle clicks (press and release UIActivate when focused)
        {
            if (OnClick != null) OnClick(this, button);
        }
        public virtual void Scroll(float value) 
        {
            if (OnScroll != null) OnScroll(this, value);
        }
        public virtual void DragBegin()
        {
            if (OnDragBegin != null) OnDragBegin(this);
        }
        public virtual void DragEnd()
        {
            if (OnDragEnd != null) OnDragEnd(this);
        }
        public virtual void KeyStroke(in InputKeyStroke key)
        {
            if (OnKeyStroke != null) OnKeyStroke(this, key);
        }


        protected virtual void AnchorChildren()
        {
            if (Children == null) return;
            for (int i = 0; i < Children.Count; i++)
            {
                AnchorChild(Children[i]);
            }
        }
        protected virtual void AnchorChild(UIControl c)
        {
            var a = c.Anchor;
            if (a == UIAnchor.None) return;
            var sdiff = Size - DesignSize;
            var pos = c.DesignPosition;
            var size = c.DesignSize;
            if ((a & UIAnchor.Left) != 0)
            {
                if ((a & UIAnchor.Right) != 0) size.X += sdiff.X;
            }
            else if ((a & UIAnchor.Right) != 0)
            {
                pos.X += sdiff.X;
            }
            else if ((a & UIAnchor.LeftFrac) != 0)
            {
                pos.X = pos.X * (Size.X / DesignSize.X);
                if ((a & UIAnchor.RightFrac) != 0)
                {
                    size.X = size.X * (Size.X / DesignSize.X);
                }
            }
            else if ((a & UIAnchor.RightFrac) != 0)
            {
                pos.X = ((pos.X + size.X) * (Size.X / DesignSize.X)) - size.X;
            }
            else //center horizontal
            {
                pos.X += sdiff.X * 0.5f;
            }
            if ((a & UIAnchor.Top) != 0)
            {
                if ((a & UIAnchor.Bottom) != 0) size.Y += sdiff.Y;
            }
            else if ((a & UIAnchor.Bottom) != 0)
            {
                pos.Y += sdiff.Y;
            }
            else if ((a & UIAnchor.TopFrac) != 0)
            {
                pos.Y = pos.Y * (Size.Y / DesignSize.Y);
                if ((a & UIAnchor.BottomFrac) != 0)
                {
                    size.Y = size.Y * (Size.Y / DesignSize.Y);
                }
            }
            else if ((a & UIAnchor.BottomFrac) != 0)
            {
                pos.Y = ((pos.Y + size.Y) * (Size.Y / DesignSize.Y)) - size.Y;
            }
            else //center vertical
            {
                pos.Y += sdiff.Y * 0.5f;
            }
            c.SetPosition(pos);
            c.SetSize(size);
        }


        public void ResizeToFitChildren(bool useDesignLayouts = true)
        {
            if (Children == null) return;
            if (Children.Count == 0) return;

            var min = new Vector3(float.MaxValue);
            var max = new Vector3(float.MinValue);
            for (int i = 0; i < Children.Count; i++)
            {
                var c = Children[i];
                var cmin = useDesignLayouts ? c.DesignPosition : c.Position;
                var cmax = cmin + (useDesignLayouts ? c.DesignSize : c.Size);
                min = Vector3.Min(min, cmin);
                max = Vector3.Max(max, cmax);
            }

            //can't move this control's position, so have to assume the min is 0,0
            SetDesignSize(Vector3.Max(Vector3.Zero, max));

        }


        public void UpdateDesignPosition()
        {
            //update the design position based on current position, parent size, and anchor
            if (Parent == null) return;
            var a = Anchor;
            var pos = Position;
            var sdiff = Parent.Size - Parent.DesignSize;
            if ((a & UIAnchor.Left) != 0)
            {
                //if ((a & UIAnchor.Right) != 0) size.X -= sdiff.X;
            }
            else if ((a & UIAnchor.Right) != 0)
            {
                pos.X -= sdiff.X;
            }
            else
            {
                pos.X -= sdiff.X * 0.5f;
            }
            if ((a & UIAnchor.Top) != 0)
            {
                //if ((a & UIAnchor.Bottom) != 0) size.Y -= sdiff.Y;
            }
            else if ((a & UIAnchor.Bottom) != 0)
            {
                pos.Y -= sdiff.Y;
            }
            else
            {
                pos.Y -= sdiff.Y * 0.5f;
            }

            if (UseRounding)
            {
                pos = pos.Round();
            }
            DesignPosition = pos;
        }

        public void Focus()
        {
            Canvas?.SetFocus(this);
        }

        public void BringToFront()
        {
            //need to move this control to the end of the parent's children
            if (Parent == null) return;
            if (Parent.Children == null) return;

            var children = Parent.Children;
            var found = false;
            for (int i = 0; i < children.Count; i++)
            {
                if (found == false)
                {
                    if (children[i] == this)
                    {
                        found = true;
                    }
                    continue;
                }
                children[i - 1] = children[i];
            }
            children[children.Count - 1] = this;

            Parent.SetNeedsChildrenArrUpdate();
        }

    }

    [Flags]
    public enum UIAnchor
    {
        None = 0,
        Left = 1,
        Right = 2,
        Top = 4,
        Bottom = 8,
        All = 15,
        LeftFrac = 16,
        RightFrac = 32,
        TopFrac = 64,
        BottomFrac = 128,
    }

    public enum UITextureMode : uint
    {
        None = 0,
        RGBA = 1,//use direct colour from texture
        RGBATint = 2,//multiply texture colour with BackColour
        DistanceField = 3,//use distance field to control BackColour alpha
    }

}
