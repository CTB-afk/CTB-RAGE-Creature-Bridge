using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using System;
using System.IO;
using System.Json;
using System.Numerics;
using System.Text;

// https://github.com/ousnius/Material-Editor

namespace CodeX.Games.FO4.Files
{
    public abstract class MaterialFile : FilePack
    {
        public uint Magic { get; set; }
        public uint Version { get; set; }

        public uint TileFlags { get; set; }
        public float OffsetU { get; set; }
        public float OffsetV { get; set; }

        public float ScaleU { get; set; }
        public float ScaleV { get; set; }
        public float Alpha { get; set; }

        public byte AlphaBlendMode0 { get; set; }
        public uint AlphaBlendMode1 { get; set; }
        public uint AlphaBlendMode2 { get; set; }
        public byte AlphaTestRef { get; set; }
        public bool AlphaTest { get; set; }

        public bool ZBufferWrite { get; set; }
        public bool ZBufferTest { get; set; }
        public bool ScreenSpaceReflections { get; set; }
        public bool WetnessControlScreenSpaceReflections { get; set; }
        public bool Decal { get; set; }
        public bool TwoSided { get; set; }
        public bool DecalNoFade { get; set; }
        public bool NonOccluder { get; set; }

        public bool Refraction { get; set; }
        public bool RefractionFalloff { get; set; }
        public float RefractionPower { get; set; }

        public bool EnvironmentMapping { get; set; }
        public float EnvironmentMappingMaskScale { get; set; }
        public bool DepthBias { get; set; }

        public bool GrayscaleToPaletteColor { get; set; }
        public byte MaskWrites { get; set; }

        public MaterialFile(GameArchiveFileInfo file) : base(file)
        {
        }

        public override void Load(byte[] data)
        {
            using (var ms = new MemoryStream(data))
            {
                var r = new DataReader(ms);
                Read(r);
            }
        }

        public override byte[] Save()
        {
            return null;
        }
        public override void Read(MetaNodeReader reader)
        {
        }
        public override void Write(MetaNodeWriter writer)
        {
            //TODO: use this instead of ToXml() ?
        }

        public virtual void Read(DataReader r)
        {
            Magic = r.ReadUInt32();

            if (Magic != 0x4D534742 && Magic != 0x4D454742) //'BGSM' or 'BGEM'
            {
                throw new Exception("Invalid BGSM/BGEM magic!");
            }

            Version = r.ReadUInt32();

            TileFlags = r.ReadUInt32();
            OffsetU = r.ReadSingle();
            OffsetV = r.ReadSingle();
            ScaleU = r.ReadSingle();
            ScaleV = r.ReadSingle();

            Alpha = r.ReadSingle();
            AlphaBlendMode0 = r.ReadByte();
            AlphaBlendMode1 = r.ReadUInt32();
            AlphaBlendMode2 = r.ReadUInt32();
            AlphaTestRef = r.ReadByte();
            AlphaTest = r.ReadBoolean();

            ZBufferWrite = r.ReadBoolean();
            ZBufferTest = r.ReadBoolean();
            ScreenSpaceReflections = r.ReadBoolean();
            WetnessControlScreenSpaceReflections = r.ReadBoolean();
            Decal = r.ReadBoolean();
            TwoSided = r.ReadBoolean();
            DecalNoFade = r.ReadBoolean();
            NonOccluder = r.ReadBoolean();

            Refraction = r.ReadBoolean();
            RefractionFalloff = r.ReadBoolean();
            RefractionPower = r.ReadSingle();

            if (Version < 10)
            {
                EnvironmentMapping = r.ReadBoolean();
                EnvironmentMappingMaskScale = r.ReadSingle();
            }
            else
            {
                DepthBias = r.ReadBoolean();
            }

            GrayscaleToPaletteColor = r.ReadBoolean();

            if (Version >= 6)
            {
                MaskWrites = r.ReadByte();
            }
        }

        public string ToXml()
        {
            var sb = new StringBuilder();
            sb.AppendLine(Xml.Header);
            var name = "Material";
            Xml.OpenTag(sb, 0, name);
            ToXml(sb, 1);
            Xml.CloseTag(sb, 0, name);
            var str = sb.ToString();
            return str;
        }

        public virtual void ToXml(StringBuilder sb, int indent)
        {
            Xml.ValueTag(sb, indent, "Version", Version.ToString());

            Xml.OpenTag(sb, indent++, "Parameters");
            Xml.ValueTag(sb, indent, "TileFlags", TileFlags.ToString());
            Xml.ValueTag(sb, indent, "OffsetU", FloatUtil.ToString(OffsetU));
            Xml.ValueTag(sb, indent, "OffsetV", FloatUtil.ToString(OffsetV));
            Xml.ValueTag(sb, indent, "ScaleU", FloatUtil.ToString(ScaleU));
            Xml.ValueTag(sb, indent, "ScaleV", FloatUtil.ToString(ScaleV));
            Xml.ValueTag(sb, indent, "Alpha", FloatUtil.ToString(Alpha));
            Xml.ValueTag(sb, indent, "AlphaBlendMode0", AlphaBlendMode0.ToString());
            Xml.ValueTag(sb, indent, "AlphaBlendMode1", AlphaBlendMode1.ToString());
            Xml.ValueTag(sb, indent, "AlphaBlendMode2", AlphaBlendMode2.ToString());
            Xml.ValueTag(sb, indent, "AlphaTestRef", AlphaTestRef.ToString());
            Xml.ValueTag(sb, indent, "AlphaTest", AlphaTest.ToString());
            Xml.ValueTag(sb, indent, "ZBufferWrite", ZBufferWrite.ToString());
            Xml.ValueTag(sb, indent, "ZBufferTest", ZBufferTest.ToString());
            Xml.ValueTag(sb, indent, "ScreenSpaceReflections", ScreenSpaceReflections.ToString());
            Xml.ValueTag(sb, indent, "WetnessControlScreenSpaceReflections", WetnessControlScreenSpaceReflections.ToString());
            Xml.ValueTag(sb, indent, "Decal", Decal.ToString());
            Xml.ValueTag(sb, indent, "TwoSided", TwoSided.ToString());
            Xml.ValueTag(sb, indent, "DecalNoFade", DecalNoFade.ToString());
            Xml.ValueTag(sb, indent, "NonOccluder", NonOccluder.ToString());
            Xml.ValueTag(sb, indent, "Refraction", Refraction.ToString());
            Xml.ValueTag(sb, indent, "RefractionFalloff", RefractionFalloff.ToString());
            Xml.ValueTag(sb, indent, "RefractionPower", FloatUtil.ToString(RefractionPower));
            Xml.ValueTag(sb, indent, "EnvironmentMapping", EnvironmentMapping.ToString());
            Xml.ValueTag(sb, indent, "EnvironmentMappingMaskScale", FloatUtil.ToString(EnvironmentMappingMaskScale));
            Xml.ValueTag(sb, indent, "DepthBias", DepthBias.ToString());
            Xml.ValueTag(sb, indent, "GrayscaleToPaletteColor", GrayscaleToPaletteColor.ToString());
            Xml.ValueTag(sb, indent, "MaskWrites", MaskWrites.ToString());
            Xml.CloseTag(sb, --indent, "Parameters");
        }
    }

    public class BGSMFile : MaterialFile
    {
        public string DiffuseTexture { get; set; }
        public string NormalTexture { get; set; }
        public string SmoothSpecTexture { get; set; }
        public string GreyscaleTexture { get; set; }

        public string GlowTextureGlowTexture { get; set; }
        public string WrinklesTexture { get; set; }
        public string SpecularTexture { get; set; }
        public string LightingTexture { get; set; }
        public string FlowTexture { get; set; }
        public string DistanceFieldAlphaTexture { get; set; }
        public string EnvmapTexture { get; set; }
        public string GlowTexture { get; set; }
        public string InnerLayerTexture { get; set; }
        public string DisplacementTexture { get; set; }

        public bool EnableEditorAlphaRef { get; set; }

        public bool Translucency { get; set; }
        public bool TranslucencyThickObject { get; set; }
        public bool TranslucencyMixAlbedoWithSubsurfaceColor { get; set; }
        public Vector3 TranslucencySubsurfaceColor { get; set; }
        public float TranslucencyTransmissiveScale { get; set; }
        public float TranslucencyTurbulence { get; set; }

        public bool RimLighting { get; set; }
        public float RimPower { get; set; }
        public float BackLightPower { get; set; }
        public bool SubsurfaceLighting { get; set; }
        public float SubsurfaceLightingRolloff { get; set; }

        public bool SpecularEnabled { get; set; }
        public Vector3 SpecularColor { get; set; }
        public float SpecularMult { get; set; }
        public float Smoothness { get; set; }

        public float FresnelPower { get; set; }
        public float WetnessControlSpecScale { get; set; }
        public float WetnessControlSpecPowerScale { get; set; }
        public float WetnessControlSpecMinvar { get; set; }

        public float WetnessControlEnvMapScale { get; set; }
        public float WetnessControlFresnelPower { get; set; }
        public float WetnessControlMetalness { get; set; }

        public bool PBR { get; set; }
        public bool CustomPorosity { get; set; }
        public float PorosityValue { get; set; }

        public string RootMaterialPath { get; set; }

        public bool AnisoLighting { get; set; }
        public bool EmitEnabled { get; set; }

        public Vector3 EmittanceColor { get; set; }

        public float EmittanceMult { get; set; }
        public bool ModelSpaceNormals { get; set; }
        public bool ExternalEmittance { get; set; }

        public float LumEmittance { get; set; }

        public bool UseAdaptativeEmissive { get; set; }
        public float AdaptativeEmissive_ExposureOffset { get; set; }
        public float AdaptativeEmissive_FinalExposureMin { get; set; }
        public float AdaptativeEmissive_FinalExposureMax { get; set; }

        public bool BackLighting { get; set; }

        public bool ReceiveShadows { get; set; }
        public bool HideSecret { get; set; }
        public bool CastShadows { get; set; }
        public bool DissolveFade { get; set; }
        public bool AssumeShadowmask { get; set; }

        public bool Glowmap { get; set; }

        public bool EnvironmentMappingWindow { get; set; }
        public bool EnvironmentMappingEye { get; set; }

        public bool Hair { get; set; }
        public Vector3 HairTintColor { get; set; }

        public bool Tree { get; set; }
        public bool Facegen { get; set; }
        public bool SkinTint { get; set; }
        public bool Tessellate { get; set; }

        public float DisplacementTextureBias { get; set; }
        public float DisplacementTextureScale { get; set; }
        public float TessellationPnScale { get; set; }
        public float TessellationBaseFactor { get; set; }
        public float TessellationFadeDistance { get; set; }

        public float GrayscaleToPaletteScale { get; set; }
        public bool SkewSpecularAlpha { get; set; }

        public bool Terrain { get; set; }
        public uint UnkInt1 { get; set; }
        public float TerrainThresholdFalloff { get; set; }
        public float TerrainTilingDistance { get; set; }
        public float TerrainRotationAngle { get; set; }

        public BGSMFile(GameArchiveFileInfo file) : base(file)
        {
        }

        public override void Read(DataReader r)
        {
            base.Read(r);

            DiffuseTexture = r.ReadString4bLen();
            NormalTexture = r.ReadString4bLen();
            SmoothSpecTexture = r.ReadString4bLen();
            GreyscaleTexture = r.ReadString4bLen();

            if (Version > 2)
            {
                GlowTextureGlowTexture = r.ReadString4bLen();
                WrinklesTexture = r.ReadString4bLen();
                SpecularTexture = r.ReadString4bLen();
                LightingTexture = r.ReadString4bLen();
                FlowTexture = r.ReadString4bLen();

                if (Version >= 17)
                {
                    DistanceFieldAlphaTexture = r.ReadString4bLen();
                }
            }
            else
            {
                EnvmapTexture = r.ReadString4bLen();
                GlowTexture = r.ReadString4bLen();
                InnerLayerTexture = r.ReadString4bLen();
                WrinklesTexture = r.ReadString4bLen();
                DisplacementTexture = r.ReadString4bLen();
            }

            EnableEditorAlphaRef = r.ReadBoolean();

            if (Version >= 8)
            {
                Translucency = r.ReadBoolean();
                TranslucencyThickObject = r.ReadBoolean();
                TranslucencyMixAlbedoWithSubsurfaceColor = r.ReadBoolean();
                TranslucencySubsurfaceColor = r.ReadVector3();
                TranslucencyTransmissiveScale = r.ReadSingle();
                TranslucencyTurbulence = r.ReadSingle();
            }
            else
            {
                RimLighting = r.ReadBoolean();
                RimPower = r.ReadSingle();
                BackLightPower = r.ReadSingle();
                SubsurfaceLighting = r.ReadBoolean();
                SubsurfaceLightingRolloff = r.ReadSingle();
            }

            SpecularEnabled = r.ReadBoolean();
            SpecularColor = r.ReadVector3();
            SpecularMult = r.ReadSingle();
            Smoothness = r.ReadSingle();

            FresnelPower = r.ReadSingle();
            WetnessControlSpecScale = r.ReadSingle();
            WetnessControlSpecPowerScale = r.ReadSingle();
            WetnessControlSpecMinvar = r.ReadSingle();

            if (Version < 10)
            {
                WetnessControlEnvMapScale = r.ReadSingle();
            }

            WetnessControlFresnelPower = r.ReadSingle();
            WetnessControlMetalness = r.ReadSingle();

            if (Version > 2)
            {
                PBR = r.ReadBoolean();

                if (Version >= 9)
                {
                    CustomPorosity = r.ReadBoolean();
                    PorosityValue = r.ReadSingle();
                }
            }

            RootMaterialPath = r.ReadString4bLen();

            AnisoLighting = r.ReadBoolean();
            EmitEnabled = r.ReadBoolean();

            if (EmitEnabled)
            {
                EmittanceColor = r.ReadVector3();
            }

            EmittanceMult = r.ReadSingle();
            ModelSpaceNormals = r.ReadBoolean();
            ExternalEmittance = r.ReadBoolean();

            if (Version >= 12)
            {
                LumEmittance = r.ReadSingle();
            }

            if (Version >= 13)
            {
                UseAdaptativeEmissive = r.ReadBoolean();
                AdaptativeEmissive_ExposureOffset = r.ReadSingle();
                AdaptativeEmissive_FinalExposureMin = r.ReadSingle();
                AdaptativeEmissive_FinalExposureMax = r.ReadSingle();
            }

            if (Version < 8)
            {
                BackLighting = r.ReadBoolean();
            }

            ReceiveShadows = r.ReadBoolean();
            HideSecret = r.ReadBoolean();
            CastShadows = r.ReadBoolean();
            DissolveFade = r.ReadBoolean();
            AssumeShadowmask = r.ReadBoolean();

            Glowmap = r.ReadBoolean();

            if (Version < 7)
            {
                EnvironmentMappingWindow = r.ReadBoolean();
                EnvironmentMappingEye = r.ReadBoolean();
            }

            Hair = r.ReadBoolean();
            HairTintColor = r.ReadVector3();

            Tree = r.ReadBoolean();
            Facegen = r.ReadBoolean();
            SkinTint = r.ReadBoolean();
            Tessellate = r.ReadBoolean();

            if (Version < 3)
            {
                DisplacementTextureBias = r.ReadSingle();
                DisplacementTextureScale = r.ReadSingle();
                TessellationPnScale = r.ReadSingle();
                TessellationBaseFactor = r.ReadSingle();
                TessellationFadeDistance = r.ReadSingle();
            }

            GrayscaleToPaletteScale = r.ReadSingle();

            if (Version >= 1)
            {
                SkewSpecularAlpha = r.ReadBoolean();
            }

            if (Version >= 3)
            {
                Terrain = r.ReadBoolean();

                if (Terrain)
                {
                    if (Version == 3)
                    {
                        UnkInt1 = r.ReadUInt32();
                    }

                    TerrainThresholdFalloff = r.ReadSingle();
                    TerrainTilingDistance = r.ReadSingle();
                    TerrainRotationAngle = r.ReadSingle();
                }
            }
        }

        public override void ToXml(StringBuilder sb, int indent)
        {
            base.ToXml(sb, indent);

            Xml.OpenTag(sb, indent++, "SharedMaterial");
            Xml.StringTag(sb, indent, "DiffuseTexture", DiffuseTexture);
            Xml.StringTag(sb, indent, "NormalTexture", NormalTexture);
            Xml.StringTag(sb, indent, "SmoothSpecTexture", SmoothSpecTexture);
            Xml.StringTag(sb, indent, "GreyscaleTexture", GreyscaleTexture);
            Xml.StringTag(sb, indent, "GlowTextureGlowTexture", GlowTextureGlowTexture);
            Xml.StringTag(sb, indent, "WrinklesTexture", WrinklesTexture);
            Xml.StringTag(sb, indent, "SpecularTexture", SpecularTexture);
            Xml.StringTag(sb, indent, "LightingTexture", LightingTexture);
            Xml.StringTag(sb, indent, "FlowTexture", FlowTexture);
            Xml.StringTag(sb, indent, "DistanceFieldAlphaTexture", DistanceFieldAlphaTexture);
            Xml.StringTag(sb, indent, "EnvmapTexture", EnvmapTexture);
            Xml.StringTag(sb, indent, "GlowTexture", GlowTexture);
            Xml.StringTag(sb, indent, "InnerLayerTexture", InnerLayerTexture);
            Xml.StringTag(sb, indent, "DisplacementTexture", DisplacementTexture);
            Xml.ValueTag(sb, indent, "EnableEditorAlphaRef", EnableEditorAlphaRef.ToString());
            Xml.ValueTag(sb, indent, "Translucency", Translucency.ToString());
            Xml.ValueTag(sb, indent, "TranslucencyThickObject", TranslucencyThickObject.ToString());
            Xml.ValueTag(sb, indent, "TranslucencyMixAlbedoWithSubsurfaceColor", TranslucencyMixAlbedoWithSubsurfaceColor.ToString());
            Xml.ValueTag(sb, indent, "TranslucencySubsurfaceColor", Xml.FormatVector3(TranslucencySubsurfaceColor));
            Xml.ValueTag(sb, indent, "TranslucencyTransmissiveScale", FloatUtil.ToString(TranslucencyTransmissiveScale));
            Xml.ValueTag(sb, indent, "TranslucencyTurbulence", FloatUtil.ToString(TranslucencyTurbulence));
            Xml.ValueTag(sb, indent, "RimLighting", RimLighting.ToString());
            Xml.ValueTag(sb, indent, "RimPower", FloatUtil.ToString(RimPower));
            Xml.ValueTag(sb, indent, "BackLightPower", FloatUtil.ToString(BackLightPower));
            Xml.ValueTag(sb, indent, "SubsurfaceLighting", SubsurfaceLighting.ToString());
            Xml.ValueTag(sb, indent, "SubsurfaceLightingRolloff", FloatUtil.ToString(SubsurfaceLightingRolloff));
            Xml.ValueTag(sb, indent, "SpecularEnabled", SpecularEnabled.ToString());
            Xml.ValueTag(sb, indent, "SpecularColor", Xml.FormatVector3(SpecularColor));
            Xml.ValueTag(sb, indent, "SpecularMult", FloatUtil.ToString(SpecularMult));
            Xml.ValueTag(sb, indent, "Smoothness", FloatUtil.ToString(Smoothness));
            Xml.ValueTag(sb, indent, "FresnelPower", FloatUtil.ToString(FresnelPower));
            Xml.ValueTag(sb, indent, "WetnessControlSpecScale", FloatUtil.ToString(WetnessControlSpecScale));
            Xml.ValueTag(sb, indent, "WetnessControlSpecPowerScale", FloatUtil.ToString(WetnessControlSpecPowerScale));
            Xml.ValueTag(sb, indent, "WetnessControlSpecMinvar", FloatUtil.ToString(WetnessControlSpecMinvar));
            Xml.ValueTag(sb, indent, "WetnessControlEnvMapScale", FloatUtil.ToString(WetnessControlEnvMapScale));
            Xml.ValueTag(sb, indent, "WetnessControlFresnelPower", FloatUtil.ToString(WetnessControlFresnelPower));
            Xml.ValueTag(sb, indent, "WetnessControlMetalness", FloatUtil.ToString(WetnessControlMetalness));
            Xml.ValueTag(sb, indent, "PBR", PBR.ToString());
            Xml.ValueTag(sb, indent, "CustomPorosity", CustomPorosity.ToString());
            Xml.ValueTag(sb, indent, "PorosityValue", FloatUtil.ToString(PorosityValue));
            Xml.StringTag(sb, indent, "RootMaterialPath", RootMaterialPath);
            Xml.ValueTag(sb, indent, "AnisoLighting", AnisoLighting.ToString());
            Xml.ValueTag(sb, indent, "EmitEnabled", EmitEnabled.ToString());
            Xml.ValueTag(sb, indent, "EmittanceColor", Xml.FormatVector3(EmittanceColor));
            Xml.ValueTag(sb, indent, "EmittanceMult", FloatUtil.ToString(EmittanceMult));
            Xml.ValueTag(sb, indent, "ModelSpaceNormals", ModelSpaceNormals.ToString());
            Xml.ValueTag(sb, indent, "ExternalEmittance", ExternalEmittance.ToString());
            Xml.ValueTag(sb, indent, "LumEmittance", FloatUtil.ToString(LumEmittance));
            Xml.ValueTag(sb, indent, "UseAdaptativeEmissive", UseAdaptativeEmissive.ToString());
            Xml.ValueTag(sb, indent, "AdaptativeEmissive_ExposureOffset", FloatUtil.ToString(AdaptativeEmissive_ExposureOffset));
            Xml.ValueTag(sb, indent, "AdaptativeEmissive_FinalExposureMin", FloatUtil.ToString(AdaptativeEmissive_FinalExposureMin));
            Xml.ValueTag(sb, indent, "AdaptativeEmissive_FinalExposureMax", FloatUtil.ToString(AdaptativeEmissive_FinalExposureMax));
            Xml.ValueTag(sb, indent, "BackLighting", BackLighting.ToString());
            Xml.ValueTag(sb, indent, "ReceiveShadows", ReceiveShadows.ToString());
            Xml.ValueTag(sb, indent, "HideSecret", HideSecret.ToString());
            Xml.ValueTag(sb, indent, "CastShadows", CastShadows.ToString());
            Xml.ValueTag(sb, indent, "DissolveFade", DissolveFade.ToString());
            Xml.ValueTag(sb, indent, "AssumeShadowmask", AssumeShadowmask.ToString());
            Xml.ValueTag(sb, indent, "Glowmap", Glowmap.ToString());
            Xml.ValueTag(sb, indent, "EnvironmentMappingWindow", EnvironmentMappingWindow.ToString());
            Xml.ValueTag(sb, indent, "EnvironmentMappingEye", EnvironmentMappingEye.ToString());
            Xml.ValueTag(sb, indent, "Hair", Hair.ToString());
            Xml.ValueTag(sb, indent, "HairTintColor", Xml.FormatVector3(HairTintColor));
            Xml.ValueTag(sb, indent, "Tree", Hair.ToString());
            Xml.ValueTag(sb, indent, "Facegen", Hair.ToString());
            Xml.ValueTag(sb, indent, "SkinTint", Hair.ToString());
            Xml.ValueTag(sb, indent, "Tessellate", Hair.ToString());
            Xml.ValueTag(sb, indent, "DisplacementTextureBias", FloatUtil.ToString(DisplacementTextureBias));
            Xml.ValueTag(sb, indent, "DisplacementTextureScale", FloatUtil.ToString(DisplacementTextureScale));
            Xml.ValueTag(sb, indent, "TessellationPnScale", FloatUtil.ToString(TessellationPnScale));
            Xml.ValueTag(sb, indent, "TessellationBaseFactor", FloatUtil.ToString(TessellationBaseFactor));
            Xml.ValueTag(sb, indent, "TessellationFadeDistance", FloatUtil.ToString(TessellationFadeDistance));
            Xml.ValueTag(sb, indent, "GrayscaleToPaletteScale", FloatUtil.ToString(GrayscaleToPaletteScale));
            Xml.ValueTag(sb, indent, "SkewSpecularAlpha", SkewSpecularAlpha.ToString());
            Xml.ValueTag(sb, indent, "Terrain", Terrain.ToString());
            Xml.ValueTag(sb, indent, "UnkInt1", UnkInt1.ToString());
            Xml.ValueTag(sb, indent, "TerrainThresholdFalloff", FloatUtil.ToString(TerrainThresholdFalloff));
            Xml.ValueTag(sb, indent, "TerrainTilingDistance", FloatUtil.ToString(TerrainTilingDistance));
            Xml.ValueTag(sb, indent, "TerrainRotationAngle", FloatUtil.ToString(TerrainRotationAngle));
            Xml.CloseTag(sb, --indent, "SharedMaterial");
        }
    }

    public class BGEMFile : MaterialFile
    {
        public string BaseTexture { get; set; }
        public string GrayscaleTexture { get; set; }
        public string EnvmapTexture { get; set; }
        public string NormalTexture { get; set; }
        public string EnvmapMaskTexture { get; set; }

        public string SpecularTexture { get; set; }
        public string LightingTexture { get; set; }
        public string GlowTexture { get; set; }

        public bool BloodEnabled { get; set; }
        public bool EffectLightingEnabled { get; set; }
        public bool FalloffEnabled { get; set; }
        public bool FalloffColorEnabled { get; set; }
        public bool GrayscaleToPaletteAlpha { get; set; }
        public bool SoftEnabled { get; set; }

        public Vector3 BaseColor { get; set; }
        public float BaseColorScale { get; set; }

        public float FalloffStartAngle { get; set; }
        public float FalloffStopAngle { get; set; }
        public float FalloffStartOpacity { get; set; }
        public float FalloffStopOpacity { get; set; }

        public float LightingInfluence { get; set; }
        public byte EnvmapMinLOD { get; set; }
        public float SoftDepth { get; set; }

        public Vector3 EmittanceColor { get; set; }

        public float AdaptativeEmissive_ExposureOffset { get; set; }
        public float AdaptativeEmissive_FinalExposureMin { get; set; }
        public float AdaptativeEmissive_FinalExposureMax { get; set; }

        public bool Glowmap { get; set; }
        public bool EffectPbrSpecular { get; set; }

        public BGEMFile(GameArchiveFileInfo file) : base(file)
        {
        }

        public void Parse(string jsonstring)
        {
            var json = JsonValue.Parse(jsonstring);

            Func<string, JsonValue, JsonValue> readField = (string key, JsonValue def) =>
            {
                if (json.ContainsKey(key))
                {
                    return json[key];
                }

                return def;
            };

            BaseTexture = readField("sBaseTexture", string.Empty);
            GrayscaleTexture = readField("sGrayscaleTexture", string.Empty);
            EnvmapTexture = readField("sEnvmapTexture", string.Empty);
            NormalTexture = readField("sNormalTexture", string.Empty);
            EnvmapMaskTexture = readField("sEnvmapMaskTexture", string.Empty);

            SpecularTexture = readField("sSpecularTexture", string.Empty);
            LightingTexture = readField("sLightingTexture", string.Empty);
            GlowTexture = readField("sGlowTexture", string.Empty);

            EnvironmentMapping = readField("bEnvironmentMapping", false);
            EnvironmentMappingMaskScale = readField("fEnvironmentMappingMaskScale", 0.0f);

            BloodEnabled = readField("bBloodEnabled", false);
            EffectLightingEnabled = readField("bEffectLightingEnabled", false);
            FalloffEnabled = readField("bFalloffEnabled", false);
            FalloffColorEnabled = readField("bFalloffColorEnabled", false);
            GrayscaleToPaletteAlpha = readField("bGrayscaleToPaletteAlpha", false);
            SoftEnabled = readField("bSoftEnabled", false);

            string baseColor = readField("cBaseColor", "#ffffff");
            if (baseColor != null)
            {
                var colorStruct = System.Drawing.Color.FromArgb(Convert.ToInt32(baseColor.Substring(1), 16));
                BaseColor = new Vector3(colorStruct.R, colorStruct.G, colorStruct.B);
            }

            BaseColorScale = readField("fBaseColorScale", 0.0f);

            FalloffStartAngle = readField("fFalloffStartAngle", 0.0f);
            FalloffStopAngle = readField("fFalloffStopAngle", 0.0f);
            FalloffStartOpacity = readField("fFalloffStartOpacity", 0.0f);
            FalloffStopOpacity = readField("fFalloffStopOpacity", 0.0f);

            LightingInfluence = readField("fLightingInfluence", 0.0f);
            EnvmapMinLOD = readField("iEnvmapMinLOD", 0);
            SoftDepth = readField("fSoftDepth", 0.0f);

            string emittanceColor = readField("cEmittanceColor", "#ffffff");
            if (emittanceColor != null)
            {
                var colorStruct = System.Drawing.Color.FromArgb(Convert.ToInt32(emittanceColor.Substring(1), 16));
                EmittanceColor = new Vector3(colorStruct.R, colorStruct.G, colorStruct.B);
            }

            AdaptativeEmissive_ExposureOffset = readField("fAdaptativeEmissive_ExposureOffset", 0.0f);
            AdaptativeEmissive_FinalExposureMin = readField("fAdaptativeEmissive_FinalExposureMin", 0.0f);
            AdaptativeEmissive_FinalExposureMax = readField("fAdaptativeEmissive_FinalExposureMax", 0.0f);

            Glowmap = readField("bGlowmap", false);
            EffectPbrSpecular = readField("bEffectPbrSpecular", false);
        }

        public override void Read(DataReader r)
        {
            var magic = r.ReadUInt32();
            r.Position -= 4;

            if (magic != 0x4D454742)
            {
                var bytes = r.ReadChars((int)r.BaseStream.Length);
                Parse(new string(bytes));
                return;
            }

            base.Read(r);

            BaseTexture = r.ReadString4bLen();
            GrayscaleTexture = r.ReadString4bLen();
            EnvmapTexture = r.ReadString4bLen();
            NormalTexture = r.ReadString4bLen();
            EnvmapMaskTexture = r.ReadString4bLen();

            if (Version >= 11)
            {
                SpecularTexture = r.ReadString4bLen();
                LightingTexture = r.ReadString4bLen();
                GlowTexture = r.ReadString4bLen();
            }

            if (Version >= 10)
            {
                EnvironmentMapping = r.ReadBoolean();
                EnvironmentMappingMaskScale = r.ReadSingle();
            }

            BloodEnabled = r.ReadBoolean();
            EffectLightingEnabled = r.ReadBoolean();
            FalloffEnabled = r.ReadBoolean();
            FalloffColorEnabled = r.ReadBoolean();
            GrayscaleToPaletteAlpha = r.ReadBoolean();
            SoftEnabled = r.ReadBoolean();

            BaseColor = r.ReadVector3();
            BaseColorScale = r.ReadSingle();

            FalloffStartAngle = r.ReadSingle();
            FalloffStopAngle = r.ReadSingle();
            FalloffStartOpacity = r.ReadSingle();
            FalloffStopOpacity = r.ReadSingle();

            LightingInfluence = r.ReadSingle();
            EnvmapMinLOD = r.ReadByte();
            SoftDepth = r.ReadSingle();

            if (Version >= 11)
            {
                EmittanceColor = r.ReadVector3();
            }

            if (Version >= 15)
            {
                AdaptativeEmissive_ExposureOffset = r.ReadSingle();
                AdaptativeEmissive_FinalExposureMin = r.ReadSingle();
                AdaptativeEmissive_FinalExposureMax = r.ReadSingle();
            }

            if (Version >= 16)
            {
                Glowmap = r.ReadBoolean();
            }

            if (Version >= 20)
            {
                EffectPbrSpecular = r.ReadBoolean();
            }
        }

        public override void ToXml(StringBuilder sb, int indent)
        {
            base.ToXml(sb, indent);

            Xml.OpenTag(sb, indent++, "EffectMaterial");
            Xml.StringTag(sb, indent, "BaseTexture", BaseTexture);
            Xml.StringTag(sb, indent, "GrayscaleTexture", GrayscaleTexture);
            Xml.StringTag(sb, indent, "EnvmapTexture", EnvmapTexture);
            Xml.StringTag(sb, indent, "NormalTexture", NormalTexture);
            Xml.StringTag(sb, indent, "EnvmapMaskTexture", EnvmapMaskTexture);
            Xml.StringTag(sb, indent, "SpecularTexture", SpecularTexture);
            Xml.StringTag(sb, indent, "LightingTexture", LightingTexture);
            Xml.StringTag(sb, indent, "GlowTexture", GlowTexture);
            Xml.ValueTag(sb, indent, "BloodEnabled", BloodEnabled.ToString());
            Xml.ValueTag(sb, indent, "EffectLightingEnabled", EffectLightingEnabled.ToString());
            Xml.ValueTag(sb, indent, "FalloffEnabled", FalloffEnabled.ToString());
            Xml.ValueTag(sb, indent, "FalloffColorEnabled", FalloffColorEnabled.ToString());
            Xml.ValueTag(sb, indent, "GrayscaleToPaletteAlpha", GrayscaleToPaletteAlpha.ToString());
            Xml.ValueTag(sb, indent, "SoftEnabled", SoftEnabled.ToString());
            Xml.ValueTag(sb, indent, "BaseColor", Xml.FormatVector3(BaseColor));
            Xml.ValueTag(sb, indent, "BaseColorScale", FloatUtil.ToString(BaseColorScale));
            Xml.ValueTag(sb, indent, "FalloffStartAngle", FloatUtil.ToString(FalloffStartAngle));
            Xml.ValueTag(sb, indent, "FalloffStopAngle", FloatUtil.ToString(FalloffStopAngle));
            Xml.ValueTag(sb, indent, "FalloffStartOpacity", FloatUtil.ToString(FalloffStartOpacity));
            Xml.ValueTag(sb, indent, "FalloffStopOpacity", FloatUtil.ToString(FalloffStopOpacity));
            Xml.ValueTag(sb, indent, "LightingInfluence", FloatUtil.ToString(LightingInfluence));
            Xml.ValueTag(sb, indent, "EnvmapMinLOD", EnvmapMinLOD.ToString());
            Xml.ValueTag(sb, indent, "SoftDepth", FloatUtil.ToString(SoftDepth));
            Xml.ValueTag(sb, indent, "EmittanceColor", Xml.FormatVector3(EmittanceColor));
            Xml.ValueTag(sb, indent, "AdaptativeEmissive_ExposureOffset", FloatUtil.ToString(AdaptativeEmissive_ExposureOffset));
            Xml.ValueTag(sb, indent, "AdaptativeEmissive_FinalExposureMin", FloatUtil.ToString(AdaptativeEmissive_FinalExposureMin));
            Xml.ValueTag(sb, indent, "AdaptativeEmissive_FinalExposureMax", FloatUtil.ToString(AdaptativeEmissive_FinalExposureMax));
            Xml.ValueTag(sb, indent, "Glowmap", Glowmap.ToString());
            Xml.ValueTag(sb, indent, "EffectPbrSpecular", EffectPbrSpecular.ToString());
            Xml.CloseTag(sb, --indent, "EffectMaterial");
        }
    }
}
