# Pipe Mess

A casual mobile puzzle game for Android, built in Unity 6000.3.22f1.

Colored items travel through pipes onto a tray with limited space. Tap the items at the pipe exits to send them to the tray, and group three of the same color to clear them. Fill the tray and the level is lost.

Pipe Mess is the final project for my Master's degree (Universitat Oberta de Catalunya).

## Download

- **Google Play** (Spain): [Pipe Mess](https://play.google.com/store/apps/details?id=com.davidrecuero.mastersproject)
- **APK**: download the `.apk` file from the [latest release](https://github.com/DavidRecuero/master-project/releases/latest) and open it on the phone. Android asks once to allow installs from that app (the browser or the file manager). Android 7.1 or later.

The game needs an internet connection the first time it opens: levels 41 to 100 are downloaded from the server.

## Trying the ads and purchases

The ads (banner and interstitial) and the real-money purchases are switched on and off from Remote Config.

- **Published version (Google Play and the release APK):** they are off for every player except test accounts, which get them through a Game Override. If you need a test account, contact the author at [drecuero@uoc.edu](mailto:drecuero@uoc.edu).
- **Unity Editor:** they are on, with no money involved. Open `Assets/_Project/Scenes/Boot.unity` and press Play.
  - Purchases use Unity IAP's simulated store: the purchase window is Unity's, not Google Play's, and nothing is charged. Open the shop from the bottom bar of the main menu and buy any coin pack or *Remove ads*.
  - Ads are Google's test ads, shown as placeholders in the Editor. The banner is at the bottom of the level, and the interstitial appears between levels, after the first few.

The Editor and development builds read the Remote Config *development* environment. If the game can't reach Unity Gaming Services, both stay off: that is the safe default.

## Open the project

1. Clone the repository and open the folder with Unity Hub (the main branch is `main`).
2. Open `Assets/_Project/Scenes/Boot.unity`. The game always starts from this scene.

## Credits

### Music

Music by Matthew Pablo
www.matthewpablo.com

- "Pleasant Creek": main menu
- "Riverside Ride": gameplay

Both tracks are licensed under [CC-BY 3.0](https://creativecommons.org/licenses/by/3.0/) and were downloaded from [OpenGameArt.org](https://opengameart.org/users/matthew-pablo).

### Fonts

- [Lilita One](https://fonts.google.com/specimen/Lilita+One) by Juan Montoreano, licensed under the [SIL Open Font License 1.1](https://openfontlicense.org)
- [Nunito](https://fonts.google.com/specimen/Nunito) by Vernon Adams, Cyreal and Jacques Le Bailly, licensed under the [SIL Open Font License 1.1](https://openfontlicense.org)

### Libraries

- [Google Play Games plugin for Unity](https://github.com/playgameservices/play-games-plugin-for-unity), licensed under the [Apache License 2.0](https://www.apache.org/licenses/LICENSE-2.0)

## License

Copyright © 2026 David Recuero Redrado. All rights reserved. The source code is public so it can be read and evaluated, but it may not be used, copied, modified or distributed without the author's written permission. See [LICENSE](LICENSE).

The music, fonts and libraries listed in Credits keep their own licenses.

## Author

[David Recuero](https://www.linkedin.com/in/drecuero)