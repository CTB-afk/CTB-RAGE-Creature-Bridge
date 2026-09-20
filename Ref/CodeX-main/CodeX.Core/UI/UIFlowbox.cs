using CodeX.Core.Numerics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.UI
{


    public class UIFlowbox : UIControl
    {
        public UIFlowDirection FlowDirection = UIFlowDirection.TopToBottom;
        public HashSet<UIControl> FlowBlockers;
        public bool FlowFillChildren = true;//expand children (not blockers) to fill remaining space on side axis (perpendicular to FlowDirection)
        public Vector2 FlowSpacing = new Vector2(8);

        public void AddFlow(UIControl control)
        {
            Add(control);
            DoFlowLayout();
        }
        public void AddFlowBlocker(UIControl control)
        {
            if (FlowBlockers == null) FlowBlockers = new HashSet<UIControl>();
            FlowBlockers.Add(control);
            Add(control);
            DoFlowLayout();
        }


        protected override void AnchorChildren()
        {
            //base.AnchorChildren();
            DoFlowLayout();
        }
        protected override void AnchorChild(UIControl c)
        {
            //base.AnchorChild(c);
        }


        public virtual void DoFlowLayout()
        {
            if (Children == null) return;

            var reverse = IsFlowReverse();
            var spacex = GetFlowX(FlowSpacing);
            var spacey = GetFlowY(FlowSpacing);
            var sizey = GetFlowY(Size);
            var csizey = sizey - (spacey * 2);
            var x = spacex;
            for (int i = 0; i < Children.Count; i++)
            {
                var child = Children[i];
                if (child == null) continue;
                if (child.Visible == false) continue;
                var blocker = ((FlowBlockers != null) && FlowBlockers.Contains(child));
                var csizex = GetFlowX(child.Size);
                if (reverse == true)
                {
                    x += csizex;
                }
                if (blocker)
                {
                    var pos = GetFlowX(child.Position);
                    x = Math.Max(x, pos + spacex);//TODO: allow blockers to be in any order?
                }
                else
                {
                    var pos = GetFlowVector(x, spacey);
                    child.SetPosition(pos);
                    if (FlowFillChildren)
                    {
                        var siz = GetFlowVector(csizex, csizey, 0);
                        child.SetSize(siz);
                    }
                }
                if (reverse == false)
                {
                    x += csizex;
                }
                if (blocker == false)
                {
                    x += spacex;
                }
            }
            var s = GetFlowVector(x, sizey, 0);
            if (UseRounding)
            {
                s = s.Round();
            }
            DesignSize = s;
            Size = s;

            if (Parent is UIFlowbox pflow)
            {
                pflow.DoFlowLayout();
            }
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)] private bool IsFlowReverse()
        {
            switch (FlowDirection)
            {
                case UIFlowDirection.RightToLeft:
                case UIFlowDirection.BottomToTop:
                    return true;
                default:
                    return false;
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] private float GetFlowX(in Vector3 v)
        {
            return GetFlowX(new Vector2(v.X, v.Y));
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] private float GetFlowX(in Vector2 v)
        {
            switch (FlowDirection)
            {
                default:
                case UIFlowDirection.TopToBottom:
                case UIFlowDirection.BottomToTop:
                    return v.Y;
                case UIFlowDirection.LeftToRight:
                case UIFlowDirection.RightToLeft:
                    return v.X;
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] private float GetFlowY(in Vector3 v)
        {
            return GetFlowY(new Vector2(v.X, v.Y));
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] private float GetFlowY(in Vector2 v)
        {
            switch (FlowDirection)
            {
                default:
                case UIFlowDirection.TopToBottom:
                case UIFlowDirection.BottomToTop:
                    return v.X;
                case UIFlowDirection.LeftToRight:
                case UIFlowDirection.RightToLeft:
                    return v.Y;
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] private Vector3 GetFlowVector(float x, float y, float z = -0.001f)
        {
            switch (FlowDirection)
            {
                default:
                case UIFlowDirection.TopToBottom:
                    return new Vector3(y, x, z);
                case UIFlowDirection.BottomToTop:
                    return new Vector3(y, Size.Y - x, z);
                case UIFlowDirection.LeftToRight:
                    return new Vector3(x, y, z);
                case UIFlowDirection.RightToLeft:
                    return new Vector3(Size.X - x, y, z);
            }
        }

    }


    public class UIFlowScrollbox : UIScrollbox
    {
        public UIFlowDirection FlowDirection = UIFlowDirection.TopToBottom;
        public HashSet<UIControl> FlowBlockers = new();
        public bool FlowFillChildren = true;//expand children (not blockers) to fill remaining space


        public UIFlowScrollbox(UIFlowDirection direction) : base((direction == UIFlowDirection.TopToBottom) || (direction == UIFlowDirection.BottomToTop), (direction == UIFlowDirection.LeftToRight) || (direction == UIFlowDirection.RightToLeft))
        {
            FlowDirection = direction;
        }




        protected override void AnchorChildren()
        {

            //perform flow layout here





            //base.AnchorChildren();
            if (Children != null)
            {
                for (int i = 0; i < Children.Count; i++)
                {
                    AnchorChild(Children[i]);
                }
            }
            ContentArea.ResizeToFitChildren(false);//false allows child Position/Size to be used directly without design resizing
            UpdateScrollBars();
            UpdateContentPosition();
        }


    }


    public enum UIFlowDirection
    {
        TopToBottom,
        BottomToTop,
        LeftToRight,
        RightToLeft,
    }

}
