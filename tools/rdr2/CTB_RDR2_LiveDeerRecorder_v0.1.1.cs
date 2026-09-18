using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using WinForms = System.Windows.Forms;
using RDR2;
using RDR2.Math;
using RDR2.Native;
using RdrScreen = RDR2.UI.Screen;

namespace CTB_RDR2_LiveDeerRecorder
{
    public class Main : Script
    {
        private const string Version = "0.1.1";
        private const int DeerModelHash = unchecked((int)0x423417A7); // A_C_Deer_01
        private const int SampleIntervalMs = 50;                     // 20 Hz
        private const int MaxSessionMs = 10 * 60 * 1000;             // safety limit
        private const int FlushEveryFrames = 20;
        private const bool ProtectRecorderDeer = true;

        private enum CaptureMode
        {
            Free = 0,
            Idle = 1,
            Walk = 2,
            Trot = 3,
            Canter = 4
        }

        private sealed class BoneDef
        {
            public readonly int SeedIndex;
            public readonly int ParentSeedIndex;
            public readonly ushort Tag;
            public readonly string Name;

            public BoneDef(int seedIndex, int parentSeedIndex, ushort tag, string name)
            {
                SeedIndex = seedIndex;
                ParentSeedIndex = parentSeedIndex;
                Tag = tag;
                Name = name;
            }
        }

        private static readonly BoneDef[] SeedBones = new BoneDef[]
        {
            new BoneDef(0, -1, 0x0000, "SKEL_ROOT"),
            new BoneDef(1, 0, 0x2D31, "SKEL_Spine_Root"),
            new BoneDef(2, 1, 0xDB88, "SKEL_Pelvis"),
            new BoneDef(3, 2, 0x384A, "SKEL_Spine0"),
            new BoneDef(4, 3, 0x8398, "MH_R_Belly"),
            new BoneDef(5, 3, 0xD09F, "MH_L_Belly"),
            new BoneDef(6, 3, 0xA2AA, "MS_Muscle_002"),
            new BoneDef(7, 6, 0xFE0B, "MB_Muscle_002"),
            new BoneDef(8, 3, 0xA2AB, "MS_Muscle_003"),
            new BoneDef(9, 8, 0xFE0C, "MB_Muscle_003"),
            new BoneDef(10, 3, 0xAF09, "SKEL_R_Rib0"),
            new BoneDef(11, 10, 0x24CF, "SKEL_R_Rib0a"),
            new BoneDef(12, 11, 0x24D0, "SKEL_R_Rib0b"),
            new BoneDef(13, 3, 0xDD29, "SKEL_L_Rib0"),
            new BoneDef(14, 13, 0x0B22, "SKEL_L_Rib0a"),
            new BoneDef(15, 14, 0x0B23, "SKEL_L_Rib0b"),
            new BoneDef(16, 3, 0x5617, "MH_R_skin03"),
            new BoneDef(17, 3, 0x5577, "MH_L_skin03"),
            new BoneDef(18, 3, 0xE51A, "SKEL_st1_gut0"),
            new BoneDef(19, 3, 0xCE0A, "SKEL_st2_gut0"),
            new BoneDef(20, 3, 0x384B, "SKEL_Spine1"),
            new BoneDef(21, 20, 0x384C, "SKEL_Spine2"),
            new BoneDef(22, 21, 0x384D, "SKEL_Spine3"),
            new BoneDef(23, 22, 0x37CB, "SKEL_Neck0"),
            new BoneDef(24, 23, 0x37CC, "SKEL_Neck1"),
            new BoneDef(25, 24, 0x37CD, "SKEL_Neck2"),
            new BoneDef(26, 25, 0x37CE, "SKEL_Neck3"),
            new BoneDef(27, 26, 0x5226, "SKEL_Head"),
            new BoneDef(28, 27, 0xE4BF, "SKEL_Jaw"),
            new BoneDef(29, 27, 0xB39A, "SKEL_L_Ear0"),
            new BoneDef(30, 29, 0xB39B, "SKEL_L_Ear1"),
            new BoneDef(31, 27, 0x857A, "SKEL_R_Ear0"),
            new BoneDef(32, 31, 0x857B, "SKEL_R_Ear1"),
            new BoneDef(33, 27, 0xA0DA, "OH_LookDir"),
            new BoneDef(34, 27, 0xD66A, "PH_HeadProp"),
            new BoneDef(35, 27, 0x9382, "PH_Hat_Loc"),
            new BoneDef(36, 25, 0xE0DD, "CP_F_NeckLasso"),
            new BoneDef(37, 25, 0xBB63, "CP_L_NeckLasso"),
            new BoneDef(38, 25, 0xC409, "CP_R_NeckLasso"),
            new BoneDef(39, 25, 0xDB19, "CP_B_NeckLasso"),
            new BoneDef(40, 24, 0x44AB, "ME_Muscle_001"),
            new BoneDef(41, 22, 0x7612, "SKEL_L_Clavicle"),
            new BoneDef(42, 41, 0x93F1, "SKEL_L_UpperArm"),
            new BoneDef(43, 42, 0xD1AB, "SKEL_L_Forearm"),
            new BoneDef(44, 43, 0x872E, "SKEL_L_Hand"),
            new BoneDef(45, 44, 0xA1BB, "SKEL_L_Finger00"),
            new BoneDef(46, 45, 0xA1BC, "SKEL_L_Finger01"),
            new BoneDef(47, 46, 0x8CBD, "IK_L_Hand"),
            new BoneDef(48, 46, 0x934D, "PH_L_Hand"),
            new BoneDef(49, 46, 0xF53B, "PH_L_FrontHeel"),
            new BoneDef(50, 43, 0x3068, "MH_Gore_L_Hand"),
            new BoneDef(51, 42, 0xB1EA, "RB_L_ArmRoll"),
            new BoneDef(52, 42, 0x44AF, "ME_Muscle_005"),
            new BoneDef(53, 42, 0xD8F4, "MH_Gore_L_Forearm00"),
            new BoneDef(54, 41, 0xA2AD, "MS_Muscle_005"),
            new BoneDef(55, 54, 0xFE0E, "MB_Muscle_005"),
            new BoneDef(56, 22, 0xD612, "SKEL_R_Clavicle"),
            new BoneDef(57, 56, 0xB3F1, "SKEL_R_UpperArm"),
            new BoneDef(58, 57, 0xD3AB, "SKEL_R_Forearm"),
            new BoneDef(59, 58, 0x590E, "SKEL_R_Hand"),
            new BoneDef(60, 59, 0x41BB, "SKEL_R_Finger00"),
            new BoneDef(61, 60, 0x41BC, "SKEL_R_Finger01"),
            new BoneDef(62, 61, 0x188E, "IK_R_Hand"),
            new BoneDef(63, 61, 0x1F1E, "PH_R_Hand"),
            new BoneDef(64, 61, 0xE6D1, "PH_R_FrontHeel"),
            new BoneDef(65, 58, 0x7204, "foreLegSkel"),
            new BoneDef(66, 58, 0x91E2, "MH_Gore_R_Hand"),
            new BoneDef(67, 57, 0xBBEA, "RB_R_ArmRoll"),
            new BoneDef(68, 57, 0x44AE, "ME_Muscle_004"),
            new BoneDef(69, 57, 0x79D2, "MH_Gore_R_Forearm00"),
            new BoneDef(70, 56, 0xA2AC, "MS_Muscle_004"),
            new BoneDef(71, 70, 0xFE0D, "MB_Muscle_004"),
            new BoneDef(72, 22, 0xBBD6, "RB_L_RibCage2"),
            new BoneDef(73, 22, 0x1D47, "RB_R_RibCage2"),
            new BoneDef(74, 22, 0x3BF1, "MH_NeckLift"),
            new BoneDef(75, 74, 0xA2A9, "MS_Muscle_001"),
            new BoneDef(76, 75, 0xFE0A, "MB_Muscle_001"),
            new BoneDef(77, 22, 0xAF0C, "SKEL_R_Rib3"),
            new BoneDef(78, 77, 0x24FF, "SKEL_R_Rib3a"),
            new BoneDef(79, 78, 0x2500, "SKEL_R_Rib3b"),
            new BoneDef(80, 22, 0xDD2C, "SKEL_L_Rib3"),
            new BoneDef(81, 80, 0x0B52, "SKEL_L_Rib3a"),
            new BoneDef(82, 81, 0x0B53, "SKEL_L_Rib3b"),
            new BoneDef(83, 22, 0x5615, "MH_R_skin01"),
            new BoneDef(84, 22, 0x5575, "MH_L_skin01"),
            new BoneDef(85, 22, 0xCE0D, "SKEL_st2_gut3"),
            new BoneDef(86, 22, 0xE51D, "SKEL_st1_gut3"),
            new BoneDef(87, 21, 0xE78A, "MH_RibCage1"),
            new BoneDef(88, 21, 0xBBD5, "RB_L_RibCage1"),
            new BoneDef(89, 21, 0x1D46, "RB_R_RibCage1"),
            new BoneDef(90, 21, 0xAF0B, "SKEL_R_Rib2"),
            new BoneDef(91, 90, 0x24EF, "SKEL_R_Rib2a"),
            new BoneDef(92, 91, 0x24F0, "SKEL_R_Rib2b"),
            new BoneDef(93, 21, 0xDD2B, "SKEL_L_Rib2"),
            new BoneDef(94, 93, 0x0B42, "SKEL_L_Rib2a"),
            new BoneDef(95, 94, 0x0B43, "SKEL_L_Rib2b"),
            new BoneDef(96, 21, 0x5616, "MH_R_skin02"),
            new BoneDef(97, 21, 0x5576, "MH_L_skin02"),
            new BoneDef(98, 21, 0xCE0C, "SKEL_st2_gut2"),
            new BoneDef(99, 21, 0xE51C, "SKEL_st1_gut2"),
            new BoneDef(100, 21, 0x22CA, "ID_PH_HEART"),
            new BoneDef(101, 20, 0xE789, "MH_RibCage0"),
            new BoneDef(102, 20, 0x1D45, "RB_R_RibCage0"),
            new BoneDef(103, 20, 0xBBD4, "RB_L_RibCage0"),
            new BoneDef(104, 20, 0xAF0A, "SKEL_R_Rib1"),
            new BoneDef(105, 104, 0x24DF, "SKEL_R_Rib1a"),
            new BoneDef(106, 105, 0x24E0, "SKEL_R_Rib1b"),
            new BoneDef(107, 20, 0xDD2A, "SKEL_L_Rib1"),
            new BoneDef(108, 107, 0x0B32, "SKEL_L_Rib1a"),
            new BoneDef(109, 108, 0x0B33, "SKEL_L_Rib1b"),
            new BoneDef(110, 20, 0xCE0B, "SKEL_st2_gut1"),
            new BoneDef(111, 20, 0xE51B, "SKEL_st1_gut1"),
            new BoneDef(112, 2, 0x7910, "SKEL_Tail0"),
            new BoneDef(113, 112, 0x7911, "SKEL_Tail1"),
            new BoneDef(114, 113, 0x7912, "SKEL_Tail2"),
            new BoneDef(115, 114, 0x7913, "SKEL_Tail3"),
            new BoneDef(116, 2, 0x1AE4, "SKEL_R_Thigh"),
            new BoneDef(117, 116, 0xA930, "SKEL_R_Calf"),
            new BoneDef(118, 117, 0x836E, "SKEL_R_Foot"),
            new BoneDef(119, 118, 0xA139, "SKEL_R_Toe0"),
            new BoneDef(120, 119, 0xA13A, "SKEL_R_Toe1"),
            new BoneDef(121, 120, 0x8AAE, "IK_R_Foot"),
            new BoneDef(122, 120, 0x94FE, "PH_R_Foot"),
            new BoneDef(123, 120, 0x29D6, "PH_R_Heel"),
            new BoneDef(124, 118, 0xAA58, "MH_Gore_R_Foot00"),
            new BoneDef(125, 117, 0xCBBD, "hindLegSkel"),
            new BoneDef(126, 117, 0xD2CD, "MH_Gore_R_Calf00"),
            new BoneDef(127, 116, 0x44AC, "ME_Muscle_002"),
            new BoneDef(128, 116, 0x6257, "hindUpperLegSkel"),
            new BoneDef(129, 2, 0xFFC6, "SKEL_L_Thigh"),
            new BoneDef(130, 129, 0xD750, "SKEL_L_Calf"),
            new BoneDef(131, 130, 0xB18E, "SKEL_L_Foot"),
            new BoneDef(132, 131, 0xCF59, "SKEL_L_Toe0"),
            new BoneDef(133, 132, 0xCF5A, "SKEL_L_Toe1"),
            new BoneDef(134, 133, 0xFEDD, "IK_L_Foot"),
            new BoneDef(135, 133, 0x0A9E, "PH_L_Foot"),
            new BoneDef(136, 133, 0x9E05, "PH_L_Heel"),
            new BoneDef(137, 131, 0xA5F8, "MH_Gore_L_Foot00"),
            new BoneDef(138, 130, 0xD66D, "MH_Gore_L_Calf00"),
            new BoneDef(139, 129, 0x44AD, "ME_Muscle_003"),
            new BoneDef(140, 2, 0xA4DA, "RB_R_BumRoll"),
            new BoneDef(141, 2, 0xE2C9, "RB_R_ThighRoll"),
            new BoneDef(142, 2, 0xF133, "RB_L_ThighRoll"),
            new BoneDef(143, 2, 0x9ADA, "RB_L_BumRoll"),
            new BoneDef(144, 2, 0x5618, "MH_R_skin04"),
            new BoneDef(145, 2, 0x5578, "MH_L_skin04"),
            new BoneDef(146, 0, 0xD722, "OH_FacingDir"),
            new BoneDef(147, 0, 0x23FC, "OH_UpperFixup"),
            new BoneDef(148, 0, 0xDFDD, "OH_TorsoDir"),
            new BoneDef(149, 0, 0xB2CC, "OH_Incline"),
        };

        // These are the 104 RSC8 animation/control IDs proven NOT to be direct CPed bone tags.
        // They are metadata only in this recorder. We do not query them as bones.
        private static readonly ushort[] AlternateAnimationBoneIds = new ushort[]
        {
            0x1B91, 0x4A20, 0x5D79, 0x5D7A, 0x5D7B, 0x5D7C, 0x5D7D, 0x5D7E, 0x5D7F, 0x5D80, 0x5D81, 0x5D82,
            0x5D99, 0x5D9A, 0x5D9B, 0x5D9C, 0x5D9D, 0x5D9E, 0x5D9F, 0x5DA0, 0x5DA1, 0x5DA2, 0x5DA9, 0x5DAA,
            0x5DAB, 0x5DAC, 0x5DAD, 0x5DAE, 0x5DAF, 0x5DB0, 0x5DB1, 0x5DB2, 0x5DB9, 0x5DBA, 0x5DBB, 0x5DBC,
            0x5DBD, 0x5DBE, 0x5DBF, 0x5DC0, 0x5DC1, 0x5DC2, 0x5DC9, 0x5DCA, 0x5DCB, 0x5DCC, 0x5DCD, 0x5DCE,
            0x5DCF, 0x5DD0, 0x5DD1, 0x5DD2, 0x5DD9, 0x5DDA, 0x5DDB, 0x5DDC, 0x5DDD, 0x5DDE, 0x5DDF, 0x5DE0,
            0x5DE1, 0x5DE2, 0x5DE9, 0x5DEA, 0x5DEB, 0x5DEC, 0x5DED, 0x5DEE, 0x5DEF, 0x5DF0, 0x5DF1, 0x5DF2,
            0x5DF9, 0x5DFA, 0x5DFB, 0x5DFC, 0x5DFD, 0x5DFE, 0x5DFF, 0x5E00, 0x5E09, 0x5E0A, 0x5E0B, 0x5E0C,
            0x5E0D, 0x5E0E, 0x5E0F, 0x5E10, 0x5E11, 0x5E12, 0x6D79, 0x6D7A, 0x6D7B, 0x6D7C, 0x6D7D, 0x6D7E,
            0x6D7F, 0x6D80, 0x6D81, 0x8B91, 0xA6BF, 0xE8B7, 0xF9A0, 0xFFC7
        };

        private CaptureMode _mode = CaptureMode.Free;

        private bool _pendingBecomeDeer;
        private bool _pendingRestore;
        private bool _pendingStartRecording;
        private bool _pendingStopRecording;

        private bool _recording;
        private bool _originalModelCaptured;
        private int _originalModelHash;

        private Ped _activePed;
        private int[] _nativeBoneIndices;

        private readonly Stopwatch _sessionClock = new Stopwatch();
        private long _nextSampleMs;
        private int _frameNumber;
        private int _resolvedBoneCount;

        private string _outputRoot;
        private string _sessionDirectory;
        private StreamWriter _frameWriter;
        private StreamWriter _eventWriter;

        public Main()
        {
            Tick += OnTick;
            KeyDown += OnKeyDown;
            Aborted += OnAborted;
            Interval = 0;

            _nativeBoneIndices = new int[SeedBones.Length];
            for (int i = 0; i < _nativeBoneIndices.Length; i++) _nativeBoneIndices[i] = -1;

            _outputRoot = Path.Combine(Environment.CurrentDirectory, "CTB_LiveDeerCaptures");
            Directory.CreateDirectory(_outputRoot);

            Log("CTB Live Deer Recorder v" + Version + " loaded.");
            ShowHelp();
        }

        private void OnKeyDown(object sender, WinForms.KeyEventArgs e)
        {
            try
            {
                if (e.KeyCode == WinForms.Keys.F5)
                {
                    ShowStatus();
                }
                else if (e.KeyCode == WinForms.Keys.F6)
                {
                    _pendingBecomeDeer = true;
                }
                else if (e.KeyCode == WinForms.Keys.F7)
                {
                    _pendingStartRecording = true;
                }
                else if (e.KeyCode == WinForms.Keys.F8)
                {
                    _pendingStopRecording = true;
                }
                else if (e.KeyCode == WinForms.Keys.F9)
                {
                    _pendingRestore = true;
                }
                else if (e.KeyCode == WinForms.Keys.F10)
                {
                    CycleMode();
                }
                else if (e.KeyCode == WinForms.Keys.F11)
                {
                    AddManualMarker();
                }
                else if (e.KeyCode == WinForms.Keys.NumPad1)
                {
                    SetMode(CaptureMode.Idle);
                }
                else if (e.KeyCode == WinForms.Keys.NumPad2)
                {
                    SetMode(CaptureMode.Walk);
                }
                else if (e.KeyCode == WinForms.Keys.NumPad3)
                {
                    SetMode(CaptureMode.Trot);
                }
                else if (e.KeyCode == WinForms.Keys.NumPad4)
                {
                    SetMode(CaptureMode.Canter);
                }
                else if (e.KeyCode == WinForms.Keys.NumPad5)
                {
                    SetMode(CaptureMode.Free);
                }
            }
            catch (Exception ex)
            {
                Log("Key handler error: " + ex);
            }
        }

        private void OnTick(object sender, EventArgs e)
        {
            try
            {
                if (_pendingBecomeDeer)
                {
                    _pendingBecomeDeer = false;
                    BecomeDeer();
                }

                if (_pendingRestore)
                {
                    _pendingRestore = false;
                    if (_recording) StopRecording("restore_requested");
                    RestoreOriginalModel();
                }

                if (_pendingStartRecording)
                {
                    _pendingStartRecording = false;
                    StartRecording();
                }

                if (_pendingStopRecording)
                {
                    _pendingStopRecording = false;
                    StopRecording("user_stop");
                }

                if (!_recording) return;

                Ped ped = Game.Player.Character;
                if (ped == null || !ped.Exists())
                {
                    StopRecording("player_ped_missing");
                    return;
                }

                if (ped.Model.Hash != DeerModelHash)
                {
                    StopRecording("player_is_no_longer_A_C_Deer_01");
                    return;
                }

                _activePed = ped;

                long elapsed = _sessionClock.ElapsedMilliseconds;
                if (elapsed >= MaxSessionMs)
                {
                    StopRecording("max_session_duration_reached");
                    return;
                }

                if (elapsed >= _nextSampleMs)
                {
                    CaptureFrame(ped, elapsed);
                    _nextSampleMs += SampleIntervalMs;

                    // If the game stalled, do not burst-capture old samples.
                    if (_nextSampleMs < elapsed - SampleIntervalMs)
                        _nextSampleMs = elapsed + SampleIntervalMs;
                }
            }
            catch (Exception ex)
            {
                Log("Tick error: " + ex);
                if (_recording)
                    StopRecording("exception_" + ex.GetType().Name);
            }
        }

        private void OnAborted(object sender, EventArgs e)
        {
            try
            {
                if (_recording) StopRecording("script_aborted");
            }
            catch
            {
            }
        }

        private void BecomeDeer()
        {
            if (_recording)
            {
                RdrScreen.PrintSubtitle("CTB: Stop recording before changing player model.");
                return;
            }

            Ped oldPed = Game.Player.Character;
            if (oldPed == null || !oldPed.Exists())
            {
                RdrScreen.PrintSubtitle("CTB: Player ped is unavailable.");
                return;
            }

            if (oldPed.Model.Hash == DeerModelHash)
            {
                _activePed = oldPed;
                RdrScreen.PrintSubtitle("CTB: You are already A_C_Deer_01.");
                return;
            }

            Vector3 position = oldPed.Position;
            float heading = oldPed.Heading;

            if (!_originalModelCaptured)
            {
                _originalModelHash = oldPed.Model.Hash;
                _originalModelCaptured = true;
                Log("Captured original player model: 0x" + ((uint)_originalModelHash).ToString("X8"));
            }

            Model deerModel = new Model(DeerModelHash);
            if (!deerModel.IsValid || !deerModel.IsPed)
            {
                RdrScreen.PrintSubtitle("CTB: A_C_Deer_01 model is not valid/ped.");
                return;
            }

            if (!deerModel.Request(5000))
            {
                RdrScreen.PrintSubtitle("CTB: Timed out loading A_C_Deer_01.");
                return;
            }

            PLAYER.SET_PLAYER_MODEL(Game.Player.Handle, (uint)deerModel.Hash, false);
            STREAMING.SET_MODEL_AS_NO_LONGER_NEEDED(deerModel);

            Ped deer = Game.Player.Character;
            if (deer == null || !deer.Exists())
            {
                RdrScreen.PrintSubtitle("CTB: Player model changed but deer ped was not available.");
                return;
            }

            deer.PositionNoOffset = position;
            deer.Heading = heading;
            if (ProtectRecorderDeer) deer.IsInvincible = true;

            _activePed = deer;

            Log("Player changed to A_C_Deer_01. Handle=" + deer.Handle);
            RdrScreen.PrintSubtitle("CTB: Player -> A_C_Deer_01. F7 record, F8 stop, F9 restore.");
        }

        private void RestoreOriginalModel()
        {
            if (!_originalModelCaptured)
            {
                RdrScreen.PrintSubtitle("CTB: No original model was captured by this script.");
                return;
            }

            Ped current = Game.Player.Character;
            if (current == null || !current.Exists())
            {
                RdrScreen.PrintSubtitle("CTB: Current player ped is unavailable.");
                return;
            }

            Vector3 position = current.Position;
            float heading = current.Heading;

            Model original = new Model(_originalModelHash);
            if (!original.IsValid || !original.IsPed)
            {
                RdrScreen.PrintSubtitle("CTB: Saved original model is no longer valid.");
                return;
            }

            if (!original.Request(5000))
            {
                RdrScreen.PrintSubtitle("CTB: Timed out loading the original player model.");
                return;
            }

            PLAYER.SET_PLAYER_MODEL(Game.Player.Handle, (uint)original.Hash, false);
            STREAMING.SET_MODEL_AS_NO_LONGER_NEEDED(original);

            Ped restored = Game.Player.Character;
            if (restored != null && restored.Exists())
            {
                restored.PositionNoOffset = position;
                restored.Heading = heading;
            }

            _activePed = restored;
            Log("Restored original player model: 0x" + ((uint)_originalModelHash).ToString("X8"));
            RdrScreen.PrintSubtitle("CTB: Original player model restored.");
        }

        private void StartRecording()
        {
            if (_recording)
            {
                RdrScreen.PrintSubtitle("CTB: Recording is already active.");
                return;
            }

            Ped ped = Game.Player.Character;
            if (ped == null || !ped.Exists() || ped.Model.Hash != DeerModelHash)
            {
                RdrScreen.PrintSubtitle("CTB: Press F6 first. Recorder requires A_C_Deer_01.");
                return;
            }

            _activePed = ped;
            if (ProtectRecorderDeer) ped.IsInvincible = true;

            string stamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture);
            string sessionName = "CTB_Deer_" + ModeName(_mode) + "_" + stamp;
            _sessionDirectory = Path.Combine(_outputRoot, sessionName);
            Directory.CreateDirectory(_sessionDirectory);

            string framePath = Path.Combine(_sessionDirectory, "frames.ndjson");
            string eventPath = Path.Combine(_sessionDirectory, "events.ndjson");

            _frameWriter = new StreamWriter(new FileStream(framePath, FileMode.Create, FileAccess.Write, FileShare.Read), new UTF8Encoding(false), 65536);
            _eventWriter = new StreamWriter(new FileStream(eventPath, FileMode.Create, FileAccess.Write, FileShare.Read), new UTF8Encoding(false), 8192);

            _resolvedBoneCount = 0;
            for (int i = 0; i < SeedBones.Length; i++)
            {
                int nativeIndex = PED.GET_PED_BONE_INDEX(ped.Handle, (int)SeedBones[i].Tag);
                _nativeBoneIndices[i] = nativeIndex;
                if (nativeIndex >= 0) _resolvedBoneCount++;
            }

            WriteMetadata(ped);

            _frameNumber = 0;
            _sessionClock.Reset();
            _sessionClock.Start();
            _nextSampleMs = 0;
            _recording = true;

            WriteEvent("session_start", "mode=" + ModeName(_mode) + "; resolvedBones=" + _resolvedBoneCount + "/" + SeedBones.Length);
            Log("Recording started: " + _sessionDirectory + " | mode=" + ModeName(_mode) + " | bones=" + _resolvedBoneCount + "/" + SeedBones.Length);

            RdrScreen.PrintSubtitle("CTB REC START: " + ModeName(_mode) + " | bones " + _resolvedBoneCount + "/150 | F8 stop.");
        }

        private void StopRecording(string reason)
        {
            if (!_recording) return;

            try
            {
                WriteEvent("session_stop", reason);
            }
            catch
            {
            }

            _sessionClock.Stop();
            long durationMs = _sessionClock.ElapsedMilliseconds;

            try
            {
                if (_frameWriter != null)
                {
                    _frameWriter.Flush();
                    _frameWriter.Dispose();
                }
            }
            catch
            {
            }

            try
            {
                if (_eventWriter != null)
                {
                    _eventWriter.Flush();
                    _eventWriter.Dispose();
                }
            }
            catch
            {
            }

            _frameWriter = null;
            _eventWriter = null;
            _recording = false;

            try
            {
                WriteSummary(reason, durationMs);
                File.WriteAllText(Path.Combine(_outputRoot, "LATEST.txt"), _sessionDirectory + Environment.NewLine, new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                Log("Summary write error: " + ex);
            }

            double hz = durationMs > 0 ? _frameNumber / (durationMs / 1000.0) : 0.0;
            Log("Recording stopped: reason=" + reason + " frames=" + _frameNumber + " durationMs=" + durationMs + " hz=" + hz.ToString("F2", CultureInfo.InvariantCulture));
            RdrScreen.PrintSubtitle("CTB REC SAVED: " + _frameNumber + " frames | " + ModeName(_mode) + " | " + _sessionDirectory);
        }

        private void CaptureFrame(Ped ped, long elapsedMs)
        {
            Vector3 pedPosition = ped.Position;
            Vector3 pedRotation = ped.Rotation;
            Vector3 pedVelocity = ped.Velocity;
            float heading = ped.Heading;
            float speed = ped.Speed;
            float height = ped.HeightAboveGround;
            string autoState = GetAutoState(ped, speed);

            Vector3[] world = new Vector3[SeedBones.Length];
            Vector3[] local = new Vector3[SeedBones.Length];
            bool[] valid = new bool[SeedBones.Length];

            for (int i = 0; i < SeedBones.Length; i++)
            {
                if (_nativeBoneIndices[i] < 0)
                {
                    valid[i] = false;
                    continue;
                }

                try
                {
                    Vector3 w = PED.GET_PED_BONE_COORDS(ped.Handle, (int)SeedBones[i].Tag, 0.0f, 0.0f, 0.0f);
                    Vector3 l = ped.GetPositionOffset(w);
                    world[i] = w;
                    local[i] = l;
                    valid[i] = IsFinite(w) && IsFinite(l);
                }
                catch
                {
                    valid[i] = false;
                }
            }

            StringBuilder sb = new StringBuilder(32768);
            sb.Append("{\"type\":\"frame\"");
            sb.Append(",\"frame\":").Append(_frameNumber);
            sb.Append(",\"tMs\":").Append(elapsedMs);
            sb.Append(",\"mode\":\"").Append(ModeName(_mode)).Append("\"");
            sb.Append(",\"autoState\":\"").Append(JsonEscape(autoState)).Append("\"");
            sb.Append(",\"ped\":{");
            sb.Append("\"position\":"); AppendVec3(sb, pedPosition);
            sb.Append(",\"rotation\":"); AppendVec3(sb, pedRotation);
            sb.Append(",\"heading\":"); AppendFloat(sb, heading);
            sb.Append(",\"velocity\":"); AppendVec3(sb, pedVelocity);
            sb.Append(",\"speed\":"); AppendFloat(sb, speed);
            sb.Append(",\"heightAboveGround\":"); AppendFloat(sb, height);
            sb.Append("}");

            sb.Append(",\"bones\":[");
            for (int i = 0; i < SeedBones.Length; i++)
            {
                if (i > 0) sb.Append(",");
                sb.Append("{\"i\":").Append(i);
                if (!valid[i])
                {
                    sb.Append(",\"ok\":false}");
                    continue;
                }

                sb.Append(",\"ok\":true");
                sb.Append(",\"w\":"); AppendVec3(sb, world[i]);
                sb.Append(",\"l\":"); AppendVec3(sb, local[i]);

                int parent = SeedBones[i].ParentSeedIndex;
                if (parent >= 0 && parent < SeedBones.Length && valid[parent])
                {
                    Vector3 delta = new Vector3(
                        local[i].X - local[parent].X,
                        local[i].Y - local[parent].Y,
                        local[i].Z - local[parent].Z);
                    sb.Append(",\"entityLocalParentDelta\":");
                    AppendVec3(sb, delta);
                }
                else
                {
                    sb.Append(",\"entityLocalParentDelta\":null");
                }

                sb.Append("}");
            }
            sb.Append("]}");

            _frameWriter.WriteLine(sb.ToString());
            _frameNumber++;

            if ((_frameNumber % FlushEveryFrames) == 0)
                _frameWriter.Flush();
        }

        private void WriteMetadata(Ped ped)
        {
            string path = Path.Combine(_sessionDirectory, "meta.json");
            StringBuilder sb = new StringBuilder(65536);

            sb.AppendLine("{");
            sb.AppendLine("  \"Format\": \"CTB-RDR2-LIVE-DEER-RECORDER-v1\",");
            sb.AppendLine("  \"RecorderVersion\": \"" + Version + "\",");
            sb.AppendLine("  \"PedName\": \"A_C_Deer_01\",");
            sb.AppendLine("  \"PedModelHash\": \"0x423417A7\",");
            sb.AppendLine("  \"SampleIntervalMs\": " + SampleIntervalMs + ",");
            sb.AppendLine("  \"TargetHz\": " + (1000.0 / SampleIntervalMs).ToString("F3", CultureInfo.InvariantCulture) + ",");
            sb.AppendLine("  \"CaptureMode\": \"" + ModeName(_mode) + "\",");
            sb.AppendLine("  \"StartedUtc\": \"" + DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture) + "\",");
            sb.AppendLine("  \"SeedBoneCount\": " + SeedBones.Length + ",");
            sb.AppendLine("  \"ResolvedNativeBoneCount\": " + _resolvedBoneCount + ",");
            sb.AppendLine("  \"AlternateAnimationBoneIdCount\": " + AlternateAnimationBoneIds.Length + ",");
            sb.AppendLine("  \"Notes\": [");
            sb.AppendLine("    \"The 150 SeedBones are the original RDR2 deer seed skeleton tags from the verified CTB seed BonesMap.\",");
            sb.AppendLine("    \"The 104 AlternateAnimationBoneIds are RSC8 animation/control IDs previously proven to return native not-found (-1) from GET_PED_BONE_INDEX on live A_C_Deer_01.\",");
            sb.AppendLine("    \"Frame bone local coordinates are entity-local offsets derived from each world bone coordinate. entityLocalParentDelta is a vector difference in entity-local space, not a parent-rotation local transform.\"");
            sb.AppendLine("  ],");

            sb.AppendLine("  \"AlternateAnimationBoneIds\": [");
            for (int i = 0; i < AlternateAnimationBoneIds.Length; i++)
            {
                sb.Append("    \"0x").Append(AlternateAnimationBoneIds[i].ToString("X4")).Append("\"");
                sb.AppendLine(i + 1 < AlternateAnimationBoneIds.Length ? "," : "");
            }
            sb.AppendLine("  ],");

            sb.AppendLine("  \"Bones\": [");
            for (int i = 0; i < SeedBones.Length; i++)
            {
                BoneDef b = SeedBones[i];
                sb.Append("    {\"SeedIndex\":").Append(b.SeedIndex)
                  .Append(",\"ParentSeedIndex\":").Append(b.ParentSeedIndex)
                  .Append(",\"Tag\":\"0x").Append(b.Tag.ToString("X4"))
                  .Append("\",\"Name\":\"").Append(JsonEscape(b.Name))
                  .Append("\",\"NativeBoneIndex\":").Append(_nativeBoneIndices[i])
                  .Append("}");
                sb.AppendLine(i + 1 < SeedBones.Length ? "," : "");
            }
            sb.AppendLine("  ]");
            sb.AppendLine("}");

            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        private void WriteSummary(string reason, long durationMs)
        {
            string path = Path.Combine(_sessionDirectory, "summary.json");
            double hz = durationMs > 0 ? _frameNumber / (durationMs / 1000.0) : 0.0;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine("  \"Format\": \"CTB-RDR2-LIVE-DEER-RECORDER-SUMMARY-v1\",");
            sb.AppendLine("  \"RecorderVersion\": \"" + Version + "\",");
            sb.AppendLine("  \"CaptureMode\": \"" + ModeName(_mode) + "\",");
            sb.AppendLine("  \"StopReason\": \"" + JsonEscape(reason) + "\",");
            sb.AppendLine("  \"Frames\": " + _frameNumber + ",");
            sb.AppendLine("  \"DurationMs\": " + durationMs + ",");
            sb.AppendLine("  \"EffectiveHz\": " + hz.ToString("F6", CultureInfo.InvariantCulture) + ",");
            sb.AppendLine("  \"ResolvedNativeBones\": " + _resolvedBoneCount + ",");
            sb.AppendLine("  \"SeedBoneCount\": " + SeedBones.Length + ",");
            sb.AppendLine("  \"SessionDirectory\": \"" + JsonEscape(_sessionDirectory) + "\"");
            sb.AppendLine("}");

            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        private void WriteEvent(string type, string message)
        {
            if (_eventWriter == null) return;

            long t = _sessionClock.IsRunning ? _sessionClock.ElapsedMilliseconds : 0;
            _eventWriter.WriteLine(
                "{\"type\":\"" + JsonEscape(type) +
                "\",\"tMs\":" + t +
                ",\"frame\":" + _frameNumber +
                ",\"mode\":\"" + ModeName(_mode) +
                "\",\"message\":\"" + JsonEscape(message) + "\"}");
            _eventWriter.Flush();
        }

        private void AddManualMarker()
        {
            if (!_recording)
            {
                RdrScreen.PrintSubtitle("CTB: F11 marker requires an active recording.");
                return;
            }

            WriteEvent("manual_marker", "F11");
            RdrScreen.PrintSubtitle("CTB: Marker added at frame " + _frameNumber + ".");
        }

        private void CycleMode()
        {
            int next = ((int)_mode + 1) % 5;
            SetMode((CaptureMode)next);
        }

        private void SetMode(CaptureMode mode)
        {
            _mode = mode;
            if (_recording) WriteEvent("mode_change", ModeName(_mode));
            RdrScreen.PrintSubtitle("CTB Capture Mode: " + ModeName(_mode));
        }

        private static string ModeName(CaptureMode mode)
        {
            switch (mode)
            {
                case CaptureMode.Idle: return "IDLE";
                case CaptureMode.Walk: return "WALK";
                case CaptureMode.Trot: return "TROT";
                case CaptureMode.Canter: return "CANTER";
                default: return "FREE";
            }
        }

        private static string GetAutoState(Ped ped, float speed)
        {
            try
            {
                if (ped.IsSprinting) return "SPRINTING";
                if (ped.IsRunning) return "RUNNING";
                if (ped.IsWalking) return "WALKING";
                if (ped.IsStandingStill || speed < 0.05f) return "IDLE";
                return "MOVING";
            }
            catch
            {
                return speed < 0.05f ? "IDLE_BY_SPEED" : "MOVING_BY_SPEED";
            }
        }

        private void ShowHelp()
        {
            RdrScreen.PrintSubtitle("CTB Deer Recorder: F6 Deer | F7 REC | F8 SAVE | F9 Restore | F10 Mode | F11 Marker | Num1-5 modes | F5 Status");
        }

        private void ShowStatus()
        {
            Ped ped = Game.Player.Character;
            bool deer = ped != null && ped.Exists() && ped.Model.Hash == DeerModelHash;
            string rec = _recording ? ("REC " + _frameNumber + "f") : "not recording";
            RdrScreen.PrintSubtitle("CTB: deer=" + (deer ? "YES" : "NO") + " | " + rec + " | mode=" + ModeName(_mode) + " | out=" + _outputRoot);
        }

        private void Log(string message)
        {
            try
            {
                Directory.CreateDirectory(_outputRoot);
                string line = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture) + " " + message + Environment.NewLine;
                File.AppendAllText(Path.Combine(_outputRoot, "CTB_LiveDeerRecorder.log"), line, new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        private static bool IsFinite(Vector3 v)
        {
            return IsFinite(v.X) && IsFinite(v.Y) && IsFinite(v.Z);
        }

        private static bool IsFinite(float v)
        {
            return !float.IsNaN(v) && !float.IsInfinity(v);
        }

        private static void AppendVec3(StringBuilder sb, Vector3 v)
        {
            sb.Append("[");
            AppendFloat(sb, v.X);
            sb.Append(",");
            AppendFloat(sb, v.Y);
            sb.Append(",");
            AppendFloat(sb, v.Z);
            sb.Append("]");
        }

        private static void AppendFloat(StringBuilder sb, float value)
        {
            if (!IsFinite(value))
            {
                sb.Append("null");
                return;
            }
            sb.Append(value.ToString("R", CultureInfo.InvariantCulture));
        }

        private static string JsonEscape(string value)
        {
            if (value == null) return "";
            return value.Replace("\\", "\\\\")
                        .Replace("\"", "\\\"")
                        .Replace("\r", "\\r")
                        .Replace("\n", "\\n")
                        .Replace("\t", "\\t");
        }
    }
}