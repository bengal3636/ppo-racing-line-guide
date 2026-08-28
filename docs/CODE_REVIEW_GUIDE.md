# Code Review Guide

## Recommended review order

1. [`Assets/Scripts/RobotAgent.cs`](../Assets/Scripts/RobotAgent.cs)
   - 13-dimensional vector observation design
   - two 3-way discrete action branches
   - distance, direction, speed, terrain, checkpoint, and collision rewards
   - Rigidbody driving physics
   - LineRenderer path capture
2. [`Assets/Scripts/PlayerController.cs`](../Assets/Scripts/PlayerController.cs)
   - WASD driving
   - countdown, timer, checkpoint order, and finish record
   - the same terrain and centrifugal-force model used by the experiment
3. [`Training/Basic.yaml`](../Training/Basic.yaml)
   - PPO hyperparameters for the final one-million-step run
4. [`Training/run-91-summary.json`](../Training/run-91-summary.json)
   - sanitized final checkpoint and environment metadata
5. [`Assets/Scenes/Main.unity`](../Assets/Scenes/Main.unity)
   - Behavior Parameters, Decision Requester, Ray Perception Sensor, six checkpoints, UI, player vehicle, and trained model wiring

## Public-copy cleanup

The original 2024 snapshot contained damaged comment encoding and several experiment-only files. This portfolio copy:

- converts the two core controllers into readable UTF-8 source;
- removes unused prototype scripts and historical models;
- restores episode Rigidbody and timer state;
- removes a duplicate base `Agent` component from the scene;
- registers the `Finish` tag and Main scene in Build Settings;
- replaces machine-local ML-Agents package paths with a `release_21` Git dependency;
- retains the trained reward values, action space, observations, and final ONNX model.

The raw source project remains unchanged outside this public-copy folder.

## Research interpretation

The white line is a learned high-reward trajectory, not a mathematically proven global optimum. The user study reports an observed mean improvement in a small, fixed-order sample and does not establish a causal or statistically significant effect by itself.

