# Reproduction Guide

## Requirements

- Unity Hub
- Unity `2023.2.17f1`
- Git available to Unity Package Manager
- For training: an environment compatible with Unity ML-Agents Python trainer `1.0.0`

## Why the scene is incomplete immediately after cloning

The original research scene uses Unity Asset Store products. Their source meshes, materials, textures, and prefabs are not redistributed in this repository. Until the same products are imported, Unity will report Missing references in `Assets/Scenes/Main.unity`.

Obtain the products listed in [`THIRD_PARTY_NOTICES.md`](../THIRD_PARTY_NOTICES.md) through your own Unity Asset Store account, then import them into the project. Import TextMesh Pro Essential Resources when Unity prompts for them.

## Manual play mode

1. Open `Assets/Scenes/Main.unity`.
2. Keep the `Robot` GameObject inactive.
3. Keep the GameObject containing `PlayerController` active.
4. Enter Play mode.
5. After the three-second countdown, drive with `W`, `A`, `S`, and `D`.
6. Pass all six checkpoints in order and cross the finish trigger to display the record.

## AI inference mode

1. Disable the GameObject containing `PlayerController` so both vehicles do not run together.
2. Activate the `Robot` GameObject.
3. Verify its Behavior Parameters use behavior name `Basic` and model `Assets/Basic.onnx`.
4. Select `Inference Only` if you want to guarantee that no Python trainer connection is attempted.
5. Enter Play mode. The LineRenderer records the driven route as a white path.

## Retraining

Use the Unity ML-Agents `release_21` Python environment. From the repository root:

```powershell
mlagents-learn Training/Basic.yaml --run-id=<NEW_RUN_ID>
```

Then enter Play mode in Unity. The final historical run used a time scale of `20`; configure this through the command line or trainer configuration if reproducing its runtime settings.

Raw run checkpoints are not included. The final inference model and sanitized run metadata are sufficient for code review and inference after the scene dependencies are restored.

