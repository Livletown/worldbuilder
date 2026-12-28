# 4.4 Updates

**What it does.** Finds a newer version of the app on GitHub, downloads it, checks it and starts its installer (`AppUpdates`, which carries out `IAppUpdates` of 3.3). `ReleaseList` reads GitHub's list of versions and picks the right file for this copy of the app. `NewsText` reads what each version changed. `CheckedDownload` downloads the file. `RunningMark` tells the installer that the app is still open. `ThisCopy` says what is running: version, installed or portable, number of its music library.

**What it may use / must not do.** May use: 3.3. Must not use 4.1. It never downloads or installs anything by itself: the window asks, after a click of the user.

**Why it is built this way.** Everything about the internet is here and nowhere else. A downloaded file runs only if its SHA-256 fingerprint is the one GitHub publishes: a cut or changed download is refused. That does not protect from someone who takes over the GitHub account itself; only a paid signature would add a second lock.

The installer does the replacing (`packaging/windows/Worldbuilder.iss`), because a running program cannot replace its own files on Windows. Two installers are published: the whole app, and a light one without the music, for copies that already have the same music library (`music/library-number.txt`).
