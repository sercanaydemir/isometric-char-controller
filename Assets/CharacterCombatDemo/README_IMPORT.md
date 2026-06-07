# Character Combat Demo Import Notes

Use these folders when exporting to another project:

- `Assets/CharacterCombatDemo`
- `Assets/Pro Sword and Shield Pack`

## Required Unity Package

- Input System package: `com.unity.inputsystem`

## Demo Scene

- Open: `Assets/CharacterCombatDemo/Scenes/Demo.unity`

## If animator links ever look incorrect

Run:

- `Tools/Character/Setup UpperBody Attack Layer`

This refreshes clip assignments for combat and dodge states using the clips under:

- `Assets/CharacterCombatDemo/AnimationSources/HeroLocomotion/Clips`
- `Assets/CharacterCombatDemo/AnimationSources/HeroCombat/Clips`
