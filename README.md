
# AR Smart Home Sensor Visualisation

![Unity](https://img.shields.io/badge/Engine-Unity-000000?logo=unity)
![C#](https://img.shields.io/badge/Language-C%23-512BD4?logo=csharp)
![Meta Quest](https://img.shields.io/badge/Platform-Meta%20Quest-0467DF?logo=meta)
![Mixed Reality](https://img.shields.io/badge/Technology-Mixed%20Reality-blueviolet)

## Overview

AR Smart Home Sensor Visualisation is a mixed reality application developed using Unity and C# for the Meta Quest 3S.

The application explores how augmented reality can improve the accessibility, interpretation and visualisation of smart home sensor data by integrating digital information directly into a user's physical environment.

Rather than relying on conventional dashboards, users can place and interact with virtual sensor objects within their surroundings, allowing sensor information to be viewed in a meaningful spatial context.

This project was developed as part of my Computer Science with Games Programming degree dissertation.

## Project Objectives

- Develop an intuitive mixed reality interface for smart home monitoring.
- Visualise IoT sensor information within a physical environment.
- Implement interactive and spatially positioned virtual objects.
- Develop a persistent system for managing sensor placements.
- Explore alternative approaches to conventional smart home dashboards.
- Apply user-centred design principles to mixed reality development.

## Key Features

### Mixed Reality Environment

- Meta Quest passthrough integration.
- Real-world spatial interaction.
- Virtual objects positioned within the physical environment.
- Immersive sensor data visualisation.

### Sensor Management

Users can manage virtual sensor representations through an interactive interface.

- Select and place virtual sensors.
- Associate virtual objects with sensor information.
- Reposition existing sensors.
- Confirm sensor placement.
- Delete unwanted sensors.
- Preserve sensor placements between sessions.

### Interactive User Interface

The application combines camera-relative and world-space user interfaces to provide an intuitive interaction experience.

- Camera-relative sensor selection interface.
- World-space sensor information panels.
- Contextual interaction controls.
- Dynamic sensor information display.
- Dedicated placement and management controls.

### Sensor Data Visualisation

Sensor information is displayed through interactive panels associated with individual virtual sensor objects.

The system was originally designed around integration with the iMonnit IoT platform. Due to limitations surrounding API access, the final prototype utilises representative sensor data to demonstrate its visualisation and interaction capabilities.

### Spatial Persistence

The application incorporates spatial anchoring and persistence mechanisms, allowing virtual sensor placements to be retained across application sessions.

## Technologies Used

| Technology | Purpose |
|---|---|
| Unity | Application development and rendering |
| C# | Application logic and system implementation |
| Meta Quest 3S | Mixed reality hardware |
| Meta XR | Mixed reality integration |
| Spatial Anchors | Persistent virtual object placement |
| World Space UI | Contextual information visualisation |
| IoT | Smart home sensor data representation |
| Git | Version control |

## System Architecture

The application is structured around several interconnected systems:

| System | Responsibility |
|---|---|
| Sensor Selection | Selecting sensors for placement |
| Sensor Management | Managing individual sensor objects |
| Placement System | Positioning and repositioning virtual objects |
| Visualisation System | Presenting sensor information |
| Persistence System | Maintaining spatial sensor placements |
| Interaction System | Handling user input and interactions |

The separation of these responsibilities supports maintainability and future development, including the potential integration of live IoT data sources.

## Application Workflow

1. Launch the application on the Meta Quest headset.
2. Select a sensor from the sensor selection interface.
3. Position the virtual sensor within the physical environment.
4. Confirm its placement.
5. Interact with the sensor to display its associated information.
6. Reposition or remove sensors as required.
7. Return to previously configured sensor placements in subsequent sessions.

## Technical Skills Demonstrated

- Object-oriented programming.
- C# software development.
- Mixed reality application development.
- Spatial computing.
- Human-computer interaction.
- User interface design.
- Data visualisation.
- Software architecture.
- Persistent data management.
- Hardware and software integration.
- Iterative development and problem-solving.
- Technical research and evaluation.

## Getting Started

### Prerequisites

- Unity Editor.
- Android Build Support for Unity.
- Meta Quest 3 or Quest 3S.
- Meta Quest Developer Mode enabled.
- Required Meta XR dependencies.

### Installation

1. Clone or download this repository.
2. Open the project through Unity Hub.
3. Allow Unity to resolve the required project dependencies.
4. Configure the Android build target.
5. Connect a compatible Meta Quest headset.
6. Build and deploy the application.

## Current Limitations

- The final prototype uses representative sensor data rather than a live IoT connection.
- The application is primarily designed for Meta Quest mixed reality hardware.
- Further development would be required before deployment within a production smart home environment.

## Future Development

Potential improvements and extensions include:

- Live iMonnit API integration.
- Real-time IoT sensor monitoring.
- Historical sensor data visualisation.
- Environmental alerts and notifications.
- Support for additional IoT platforms.
- Expanded sensor compatibility.
- Multi-user mixed reality environments.
- Remote smart home monitoring.
- Further accessibility and usability improvements.

## Academic Context

This project was developed as an undergraduate dissertation investigating the application of augmented reality within smart home environments.

The research explores how spatial computing and human-computer interaction can provide an alternative to traditional methods of accessing and interpreting IoT sensor information.

The project combines academic research with the practical development of a functional mixed reality prototype.

## Author

**Jak Wilkinson**

Computer Science with Games Programming

Developed as an undergraduate dissertation project.
