# RiffTight — Product & Technical Specification

**Version:** 1.3  
**Status:** Initial development  
**Platform:** Windows desktop  
**Technology:** C#, .NET, WinUI 3, XAML

---

## 1. Project overview

RiffTight is a native Windows metronome application designed primarily for musicians practising with precision, particularly guitarists working on technically demanding music.

The application should provide accurate, reliable timing, a straightforward interface, and useful practice tools without unnecessary complexity.

The guiding principle is:

**A dependable metronome that works locally, without accounts, subscriptions, or internet connectivity.**

## 2. Core principles

- Native Windows desktop application using WinUI 3.
- Written in C# and .NET, with XAML for the UI.
- Offline-first and fully functional without an internet connection.
- No accounts, authentication, cloud synchronisation, telemetry, or remote services.
- Settings and presets stored locally.
- Audio timing must be reliable and independent of UI rendering.
- Keep the architecture maintainable and testable.
- Avoid unnecessary frameworks, dependencies, and abstractions.

## 3. Functional requirements

### 3.1 Tempo control

- BPM range: 40–300.
- Allow direct BPM entry.
- Provide controls to increase and decrease tempo.
- Display the current BPM clearly.
- Start and stop the metronome.

### 3.2 Time signatures

Support the following time signatures:

- 2/4
- 3/4
- 4/4
- 5/4
- 6/8
- 7/8
- 9/8
- 12/8

The metronome must correctly interpret the beat unit for each time signature, including compound time signatures.

### 3.3 Accents

- Accent the first beat of each measure by default.
- Allow the accent sound to be configured.
- Allow accent volume to be adjusted.

### 3.4 Subdivisions

Support:

- Quarter notes
- Eighth notes
- Sixteenth notes
- Eighth-note triplets

Subdivision playback must remain accurately synchronised with the main beat.

### 3.5 Visual feedback

- Display a visual beat indicator.
- Clearly distinguish accented beats from regular beats.
- Indicate the current position within a measure.

### 3.6 Tap tempo

Allow the user to tap a button or designated key to determine the current tempo.

The calculated BPM should be based on recent taps and should handle inconsistent intervals sensibly.

### 3.7 Audio settings

- Configurable metronome volume.
- Distinct sounds for regular and accented beats.
- Reliable, low-latency audio playback.
- Handle audio-device changes gracefully where possible.

### 3.8 Practice timer

Include a practice timer that can run alongside the metronome.

Requirements:

- Preset durations: 5, 10, 15, 30, and 60 minutes.
- Allow a custom duration.
- Starting the timer should start the metronome.
- Display the remaining time.
- Automatically stop the metronome when the timer expires.
- Allow the timer to be cancelled or reset.

The timer must calculate elapsed time independently of UI update frequency. It must not rely on a UI timer being perfectly punctual.

## 4. Advanced features

These features should be implemented after the core metronome is reliable.

### 4.1 Tempo ramps

Gradually increase or decrease the tempo over a configurable period.

Useful for gradually building speed during practice.

### 4.2 Polyrhythms

Support common polyrhythmic patterns, including:

- 3:2
- 4:3
- 5:4

### 4.3 Practice sessions

Allow users to create multi-section practice sessions with different tempos and configurations.

### 4.4 Presets

Allow configurations and practice sessions to be saved and loaded locally.

## 5. Technical architecture

The application should separate presentation, application logic, domain logic, and audio processing.

Suggested structure:

**Presentation**
- WinUI 3 pages and controls
- ViewModels
- User interaction and visual feedback

**Application**
- Metronome configuration
- Tempo and time-signature management
- Practice session management
- Timer management

**Domain**
- Tempo
- Time signature
- Beat
- Subdivision
- Metronome configuration
- Practice session

**Audio**
- Audio output management
- Click sound generation
- Beat scheduling
- Accent and subdivision playback

The exact project and folder structure can evolve as implementation progresses.

### 5.1 Audio engine requirements

Audio scheduling is a critical part of the application.

- Audio timing must not depend on the UI thread.
- Avoid using `DispatcherTimer` or `Task.Delay` as the primary beat scheduler.
- Use a suitable high-resolution scheduling approach.
- Pre-schedule audio events where practical.
- Minimise timing drift over long periods.
- Handle tempo changes without introducing unnecessary timing errors.
- Keep the audio engine independently testable.

The audio library should be selected after evaluating suitable options, such as NAudio.

### 5.2 Timer implementation

The practice timer must use elapsed-time calculations based on a reliable clock rather than counting UI timer ticks.

UI updates should only determine how frequently the displayed remaining time is refreshed, not the actual timer duration.

## 6. Testing requirements

The core timing and domain logic should be testable independently of the UI.

Tests should cover:

- BPM interval calculations.
- Beat progression.
- Measure boundaries.
- Time-signature interpretation.
- Subdivision timing.
- Accent placement.
- Tempo changes.
- Tap-tempo calculations.
- Tempo ramps.
- Practice timer calculations.
- Timer expiry, cancellation, and reset.
- Long-running timing accuracy.

## 7. Development milestones

Development should proceed incrementally. Do not attempt to implement everything at once.

### Milestone 1 — Project setup

- Create a blank WinUI 3 application.
- Configure the .NET project.
- Establish the solution structure.
- Confirm that the application builds and runs successfully.

**Status: Complete.**

### Milestone 2 — Basic UI

- Create the basic application layout.
- Add a BPM display and input.
- Add tempo increase/decrease controls.
- Add a start/stop button.
- Use a default tempo of 120 BPM.
- Wire up the basic UI interactions.

No audio functionality is required yet.

### Milestone 3 — Domain logic and audio engine

- Implement the core tempo and time-signature logic.
- Implement beat progression and subdivision calculations.
- Evaluate and select an audio library.
- Implement reliable click playback.
- Introduce automated tests.

### Milestone 4 — UI integration

- Connect the UI to the metronome engine.
- Add visual beat feedback.
- Add time-signature selection.
- Add subdivision selection.
- Add accent handling.

### Milestone 5 — Additional functionality

- Implement tap tempo.
- Add audio settings.
- Add keyboard shortcuts.
- Implement the practice timer.
- Introduce tempo ramps and other advanced features where appropriate.

### Milestone 6 — Refinement

- Improve the overall interface.
- Handle audio-device changes.
- Test long-running timing accuracy.
- Investigate performance and latency.
- Fix bugs and refine the user experience.

## 8. Development guidelines

When implementing RiffTight:

1. Work incrementally, completing one milestone before moving on.
2. Explain the proposed design before implementing major components.
3. Discuss dependencies and trade-offs where relevant.
4. Avoid introducing unnecessary frameworks or services.
5. Keep the application completely independent of online services.
6. Prefer straightforward, maintainable code.
7. Write tests for important domain and timing logic.
8. Ask for clarification when requirements are ambiguous.
9. Do not implement advanced features prematurely.

The goal is to build a solid foundation before adding complexity.

---

**End of specification**