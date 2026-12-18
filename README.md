# Gravity Express

Gravity Express is a third-person 3D space-delivery game built in Unity. Play as an astronaut using power boots and planetary gravity to travel between spherical worlds, collect a package, protect it from hard landings and asteroid impacts, and deliver it to the destination beacon.

## Current Gameplay

- Explore a large multi-planet route with spherical gravity, scaled planets, landable moons, atmospheres, surface landmarks, and collidable craters.
- Walk and jump around planets or charge a power-boots launch to travel through space.
- Adjust launch power, preview the predicted trajectory, steer in flight, and use a directional boost.
- Recharge the boost after three successful landings.
- Recover to the last launch point after a missed jump or while grounded.
- Navigate with a live minimap showing the player, planets, asteroid belts, package pickup, and delivery destination.
- Carry a package whose condition can be reduced by rough landings and asteroid collisions.
- Complete the delivery at the beacon and receive a cargo-condition score and star rating.
- Travel through route asteroid belts and a galaxy filled with background and world-space stars.
- Hear procedural music and sound effects for footsteps, launches, boosts, warnings, impacts, package actions, UI, and delivery.

## Controls

| Input | Action |
| --- | --- |
| **WASD / Arrow Keys** | Walk and turn; steer while flying |
| **Mouse** | Look around and aim a launch |
| **Space** | Normal jump; move upward while flying |
| **Left Ctrl** | Move downward while flying |
| **Mouse Wheel** | Adjust power-boots launch power |
| **Hold Left Shift** | Charge a power-boots launch and show its trajectory |
| **Release Left Shift** | Launch |
| **F** | Use the in-flight boost when charged |
| **E** | Pick up a nearby package |
| **Q** | Set down the package while grounded |
| **R** | Return to the last launch point while grounded |
| **M** | Show or hide the minimap |
| **L** | Show or hide the minimap legend |
| **Esc** | Pause or resume the game |
| **F8** | Open or close the score preview in the Unity Editor |

## Main Systems

- Planet-relative gravity and character alignment
- Charged launches, trajectory prediction, air steering, boost recharge, and deep-space recovery
- Runtime planet layout, atmosphere shells, gravity boundaries, moons, asteroid belts, and galaxy stars
- Package pickup, checkpoint restoration, impact damage, cargo condition, delivery scoring, and star ratings
- Third-person camera, route minimap, pause menu, main menu, and delivery results UI
- Procedural soundtrack and gameplay sound effects

## Development Information

- **Engine:** Unity 6 (`6000.6.0f1`)
- **Render Pipeline:** Universal Render Pipeline (URP)
- **Main gameplay scene:** `Assets/Scenes/Gameplay.unity`
- **Main menu scene:** `Assets/Scenes/MainMenu.unity`
- **Primary platform:** Desktop keyboard and mouse

## Team

### Parleen Bagga

- Develop and improve the core gameplay systems.
- Refine player movement, planetary gravity, and camera controls.
- Integrate the team's work and help troubleshoot technical problems.

### Adarsh Shresth

- Design and improve the level layout and delivery route.
- Place planets, asteroids, packages, and environmental objects.
- Playtest the level and help balance movement and level difficulty.

### Shivam Patel

- Develop the game's visual style, materials, and environmental art.
- Improve the astronaut, package, lighthouse, and space environment.
- Help create UI, animation, audio, and other presentation elements.

All team members collaborate across programming, art, design, testing, and documentation.

## Gameplay Demo

[Watch the gameplay demo on Google Drive](https://drive.google.com/file/d/1aeq9_K6_ta87XC-Xm3tG1xs9T7OiEYpT/view?usp=sharing)
