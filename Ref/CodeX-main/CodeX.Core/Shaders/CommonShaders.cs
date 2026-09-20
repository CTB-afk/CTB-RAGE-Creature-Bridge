using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Core.Shaders
{
    public class CommonShaders : Shader
    {
        public CommonShaderCopyDebugVars CopyDebugVars = new CommonShaderCopyDebugVars();

        public ShaderCodeVS EmptyVS = CoreShaders.GetCode<ShaderCodeVS>("EmptyVS");
        public ShaderCodePS CopyDirectPS = CoreShaders.GetCode<ShaderCodePS>("CopyDirectPS");
        public ShaderCodePS CopyDirectPSMS = CoreShaders.GetCode<ShaderCodePS>("CopyDirectPSMS");
        public ShaderCodePS CopyDebugPS = CoreShaders.GetCode<ShaderCodePS>("CopyDebugPS");
        public ShaderCodePS CopyDebugPSMS = CoreShaders.GetCode<ShaderCodePS>("CopyDebugPSMS");



        public CommonShaders()
        {
            Name = "Common";

            VarBuffers[CopyDebugVars.Name] = CopyDebugVars;

            AllCode = new ShaderCode[]
            {
                EmptyVS,
                CopyDirectPS,
                CopyDirectPSMS,
                CopyDebugPS,
                CopyDebugPSMS,
            };

            CopyDebugPS.InitVars(CopyDebugVars);
            CopyDebugPSMS.InitVars(CopyDebugVars);

        }

        public override Shader Create()
        {
            return new CommonShaders();
        }
    }

    public class CommonShaderCopyDebugVars : ShaderVarBuffer
    {
        public ShaderVar SampleCount = new ShaderVar(ShaderVarType.UInt, "DebugSampleCount");
        public ShaderVar SampleMult = new ShaderVar(ShaderVarType.Float, "DebugSampleMult");
        public ShaderVar DepthDisplay = new ShaderVar(ShaderVarType.UInt, "DebugDepthDisplay");
        public ShaderVar AlphaDisplay = new ShaderVar(ShaderVarType.UInt, "DebugAlphaDisplay");

        public CommonShaderCopyDebugVars()
        {
            Name = "CommonDebugCopyVars";
            Init(true, SampleCount, SampleMult, DepthDisplay, AlphaDisplay);
        }
    }

}
