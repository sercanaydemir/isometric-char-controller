# Character Controller Setup and Progress Log

This document summarizes all major setup and implementation work completed in this project session.

## 1) Initial Scene and Character

- Added `Hero` model to scene from FBX.
- Scene used: `Assets/Scenes/SampleScene.unity`.

## 2) Input System Rebuild (Clean)

- Removed old input action asset and rebuilt a clean Input System setup.
- Current input asset:
  - `Assets/Resources/GameInput.inputactions`
- Input maps:
  - `Gameplay`
  - `UI`
- Control schemes:
  - `Keyboard&Mouse`
  - `Gamepad`
- Core gameplay actions currently configured:
  - `Move`, `Look`, `Jump` (used as Dodge trigger at runtime), `Sprint`, `Attack`, `Block`, `Interact`, `Pause`

## 3) Input Runtime Scripts

- `Assets/CharacterCombatDemo/Scripts/Input/PlayerInputSetup.cs`
  - Forces loading `Resources/GameInput` into `PlayerInput.actions`.
  - Activates input and switches to `Gameplay` map.
- `Assets/CharacterCombatDemo/Scripts/Input/GameInputReader.cs`
  - Reads gameplay actions and exposes events/state.
  - Event support includes:
    - `AttackPressed`
    - `BlockStarted`
    - `BlockCanceled`
  - Frame state support includes:
    - `DodgePressedThisFrame`

## 4) Locomotion Setup

- Animator controller created and assigned:
  - `Assets/Animators/HeroLocomotionBT.controller`
- Base Layer contains locomotion blend tree (`Speed` parameter) with:
  - Idle
  - Walk
  - Run
- Locomotion clip source folder:
  - `Assets/AnimationSources/HeroLocomotion/Clips`
- Root motion is enabled on character animator.

## 5) Movement + Animation Bridge

- `Assets/CharacterCombatDemo/Scripts/Character/HeroMovementController.cs`
  - Uses `CharacterController`
  - Applies animator root motion in `OnAnimatorMove`
  - Handles gravity + facing rotation
- `Assets/CharacterCombatDemo/Scripts/Character/HeroLocomotionAnimator.cs`
  - Drives `Speed` parameter from input state

## 6) Combat Foundation (Melee)

- Combat clip source folder:
  - `Assets/AnimationSources/HeroCombat/Clips`
- Upper-body attack architecture used.
- Controller now uses two layers:
  - `Base Layer` (locomotion)
  - `UpperBody` (combat states)
- Attack states used in `UpperBody`:
  - `LightAttack1`
  - `LightAttack2`
  - `UpperIdle`
  - `BlockIdle`
  - `DodgeRoll`
- Base Layer combat states:
  - `DodgeRoll`
  - `LightAttack3Jump`

## 7) Block System (Right Mouse)

- Added `Block` action in gameplay input.
- Right mouse triggers block (`<Mouse>/rightButton`).
- `PlayerCombatController` now supports blocking:
  - `IsBlocking` state
  - While blocking, attacks are ignored
  - Block start immediately interrupts/cancels active attack
  - Attack queue is cleared on block start
  - Transitions to `UpperBody.BlockIdle`
  - On block release, returns to `UpperBody.UpperIdle`

## 8) Combat Controller State Logic

- `Assets/CharacterCombatDemo/Scripts/Combat/PlayerCombatController.cs`
  - Converted to single-authority code-driven orchestration.
  - FIFO input buffer queue for spam resilience.
  - Combo chaining is now exit-time based (no early chain jump).
  - Per-attack timing profile support added (`AttackTimingTuning[]`).
  - Exposes runtime state for movement integration:
    - `CurrentAttackIndex`
    - `IsJumpAttackActive`

## 9) Editor Utility for Layer/Mask/States

- `Assets/Editor/CombatAnimatorLayerSetup.cs`
  - Menu item:
    - `Tools/Character/Setup UpperBody Attack Layer`
  - Configures upper-body avatar mask and combat states.
  - Assigns clips from the extracted `Clips` folders:
    - `UpperIdle` -> `Assets/AnimationSources/HeroLocomotion/Clips/Idle.anim`
    - `LightAttack1` -> `Assets/AnimationSources/HeroCombat/Clips/LightAttack1.anim`
    - `LightAttack2` -> `Assets/AnimationSources/HeroCombat/Clips/LightAttack2.anim`
    - `BlockIdle` -> `Assets/AnimationSources/HeroCombat/Clips/Block.anim`
    - `DodgeRoll` (Upper/Base) -> `Assets/AnimationSources/HeroCombat/Clips/DodgeRoll.anim`
    - `LightAttack3Jump` (Base) -> `Assets/AnimationSources/HeroCombat/Clips/JumpAttack.anim`

## 10) Current Known Notes

- There are still 3 scene-level `Missing Script` errors unrelated to core combat setup.
- MCP connectivity was unstable/timeouts in parts of the session; some live Unity operations could not be verified at those moments.
- If block state is not visible yet in Animator, run menu command once:
  - `Tools > Character > Setup UpperBody Attack Layer`

## 11) Dodge System Integration (Space = Dodge)

- `Gameplay/Jump` input is consumed as dodge trigger at runtime.
- New dodge flow script:
  - `Assets/CharacterCombatDemo/Scripts/Combat/PlayerDodgeController.cs`
  - Handles dodge state, cooldown, direction lock, and hybrid movement fallback.
- `HeroMovementController` integrates dodge-specific movement handling.
- `PlayerCombatController` and dodge state now gate each other to avoid conflict.
- `Hero` has `PlayerDodgeController` attached in `SampleScene`.

## 12) Dodge Animation Stability Notes

- Roll import settings that resolved the visual issue:
  - `Bake Into Pose = true`
  - `Based Upon = Original`
- This fixed the mid-roll axis/spin artifact.

## 13) Combat Flow Updates (Snappy + Controlled)

- Active combo flow is now 3 hits:
  - `LightAttack1 -> LightAttack2 -> LightAttack3Jump`
- `LightAttack3Jump` runs as full-body on Base Layer.
- Early chain handoff remains disabled; chaining occurs at attack exit threshold.
- Global single attack timing fields were replaced by per-attack profiles:
  - `AttackTimingTuning[]` (`crossfadeDuration`, `exitNormalizedTime`, `acquireTimeout`)
  - `upperLayerGeneralCrossfadeDuration` for non-attack upper-layer transitions
- Movement side has per-attack horizontal root-motion scaling:
  - `AttackMovementTuning[]`
  - default scales: `Attack1=1.0`, `Attack2=0.9`, `Attack3Jump=0.45`
- Jump attack currently uses original animation motion (no extra scripted vertical impulse).
- Current scene dodge tuning on `Hero` (`PlayerDodgeController`):
  - `dodgeExitNormalizedTime: 0.99`

## 14) Tooling Update

- `Assets/Editor/CombatAnimatorLayerSetup.cs` updated:
  - Adds/refreshes `DodgeRoll` setup.
  - Refreshes `LightAttack3Jump` base-layer setup.
  - Uses extracted `.anim` clips from `HeroLocomotion/Clips` and `HeroCombat/Clips`.

## 15) Main Files Touched

- `Assets/Resources/GameInput.inputactions`
- `Assets/CharacterCombatDemo/Scripts/Input/PlayerInputSetup.cs`
- `Assets/CharacterCombatDemo/Scripts/Input/GameInputReader.cs`
- `Assets/CharacterCombatDemo/Scripts/Character/HeroLocomotionAnimator.cs`
- `Assets/CharacterCombatDemo/Scripts/Character/HeroMovementController.cs`
- `Assets/CharacterCombatDemo/Scripts/Combat/PlayerCombatController.cs`
- `Assets/CharacterCombatDemo/Scripts/Combat/PlayerDodgeController.cs`
- `Assets/Editor/CombatAnimatorLayerSetup.cs`
- `Assets/Animators/HeroLocomotionBT.controller`
- `Assets/Animators/HeroUpperBody.mask`
