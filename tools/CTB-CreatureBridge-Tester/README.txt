CTB RAGE Creature Bridge Tester - Milestone 02
================================================

HOW TO RUN
1) Extract this folder anywhere on Windows 10/11.
2) Double-click: CTB-CreatureBridge-Tester.bat
3) Enter a creature seed (default: deer).
4) Select an RDR2 asset/export folder and press Scan RDR2.
5) Select a GTA5 asset/export folder and press Scan GTA5.
6) Open the Golden Deer / Summary tab.
7) Export Manifest JSON and send it back to ChatGPT if you want the next conversion step checked.

WHAT THIS BUILD DOES NOW
- Windows GUI, no install required.
- Scans RAGE asset extensions: YFT/YDD/YDR/YTD/YCD/YED/YLD/YBN/YMT/XML/META/AWC/RPF.
- Classifies visual, animation, cloth, metadata and interaction candidates.
- Detects skin/carcass/pelt/carry/stow/horse-related names.
- Generates a Golden Deer preflight summary.
- Suggests a GTA animal host for common species.
- Exports a JSON manifest for the Creature Bridge engine.
- Never changes game files.

CURRENT LIMITATION
This is the runnable Milestone 02 TESTER FRONT-END. Direct binary RSC8 -> RSC7 conversion is still being connected to the CodeX bridge engine and needs a Windows/.NET build plus real RDR2/GTA Deer fixtures. The GUI intentionally labels this as ANALYZER MODE so it does not pretend a conversion succeeded when it has not.

BEST INPUT
Use folders where you have exported/extracted the relevant animal assets from CodeX/RDR2 and GTA5. A raw game folder can be scanned, but this build does not yet parse files inside RPF archives by itself.
