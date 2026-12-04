# 3.2 Editing tools

**What it does.** Turning mouse and pen input into map commands: pen tool with snapping feedback, selection, split and merge, style and roughness brush.

**What it may use / must not do.** May use: set 1 and 3.1. Changes the map only through commands from 1.5.

**Why it is built this way.** Tools only translate input into commands; the commands themselves live in the model, so they can be tested without a mouse.

Arrives in step 4.
