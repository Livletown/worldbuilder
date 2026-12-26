# 1.16 Examples

**What it does.** Builds the example world shown by File > Demo map and in the pictures of the wiki: two islands with terrain, cultures, regions, states, dynasties, offices, a history and old-map drawings (`ExampleWorld.Build`).

**What it may use / must not do.** May use the other subsets of the model, only through their commands and planners. It draws nothing on the screen and reads no file. No other subset of the model may use it.

**Why it is built this way.** A new user learns more from a finished world than from an empty one. Built in code with the app's own commands, it cannot be out of date: when a command changes, this no longer compiles or its test fails. The seeds are fixed, so everyone sees the same world.
