# Medieval Kingdoms — Unity Prototype

Starter foundation for **Unity 6 (6000.7.1f1)**, targeting PC and Android.

## Included
- Third-person CharacterController movement, jump, camera orbit, and melee attack.
- Health/damage/death component.
- Monster pursuit and melee attack AI (does not require a baked NavMesh).
- Basic on-screen combat HUD.
- Editor scene generator that creates a playable forest test arena.

## Add it to Unity
1. Open your Unity 6 project.
2. Copy the `Assets` folder from this repository into the root of your Unity project (merge folders if prompted).
3. Wait for Unity to compile.
4. In Unity, select **Medieval Kingdoms → Build Prototype Scene**.
5. Open the generated scene at `Assets/MedievalKingdoms/Scenes/PrototypeForest.unity` and press Play.

## Controls
- **WASD**: move
- **Mouse**: look around
- **Space**: jump
- **Left mouse button / J**: sword attack

The scripts expose public methods such as `Attack()` and `TakeDamage(float)` so mobile UI buttons can call them. The first milestone is a PC-playable prototype; touch controls and Android input polish are next.

## Notes
- The scene generator is an Editor utility; it runs inside the Unity Editor.
- This is a gameplay foundation, not a finished game. Placeholder primitives are used for the player, monsters, trees, and environment.
- No third-party assets or paid packages are required.
