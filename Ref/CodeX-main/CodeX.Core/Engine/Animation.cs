using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Engine
{
    public class Animation : MetaNode
    {
        public string Name;
        public int FrameCount;
        public float Duration;
        public bool Looping = true;//last frame should be equivalent to first one
        public bool Interpolate = true;


        public virtual AnimationFramePosition GetFramePosition(float t)
        {
            var p = new AnimationFramePosition();
            var nframes = (Looping) ? (FrameCount - 1) : FrameCount;
            var curPos = (t / Duration) * nframes;
            var alpha1 = (float)(curPos - Math.Floor(curPos));
            p.Frame0 = ((int)curPos) % FrameCount;
            p.Frame1 = (p.Frame0 + 1);// % frames;
            p.Alpha1 = Interpolate ? alpha1 : ((alpha1 > 0.5f) ? 1 : 0);
            p.Alpha0 = 1.0f - p.Alpha1;
            return p;
        }

        public virtual Vector4 Evaluate(in AnimationFramePosition frame, int track)
        {
            return Vector4.Zero;
        }


        public virtual void Read(MetaNodeReader reader)
        {
        }
        public virtual void Write(MetaNodeWriter writer)
        {
        }

        public override string ToString()
        {
            return Name;
        }
    }

    public class AnimationClip : MetaNode
    {
        public string Name;
        public Animation Animation;
        public AnimationClip[] Children;
        public float StartTime;
        public float EndTime;
        public float Speed = 1;


        public float GetPlaybackTime(double currentTime)
        {
            double scaledTime = currentTime * Speed;
            double duration = EndTime - StartTime;
            double curpos = scaledTime % duration;
            return StartTime + (float)curpos;
        }


        public virtual void Read(MetaNodeReader reader)
        {
        }
        public virtual void Write(MetaNodeWriter writer)
        {
        }

        public override string ToString()
        {
            return Name;
        }
    }



    public struct AnimationFramePosition
    {
        public int Frame0;
        public int Frame1;
        public float Alpha0;
        public float Alpha1;
    }





    public class Animator
    {
        public Entity Target;
        public Entity[] Targets;
        public double CurrentTime;
        public float ElapsedTime;
        public bool Playing = true;

        public virtual void Update(float elapsed)
        {
            ElapsedTime = elapsed;
            if (Playing) CurrentTime += elapsed;
        }

    }




}
