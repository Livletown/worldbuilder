# 3.1 Rendering

**What it does.** Drawing the map: viewport (pan, zoom), province fills and borders through Skia, level of detail, and picking (which province is under the cursor).

**What it may use / must not do.** May use: set 1.

**Why it is built this way.** Picking and map-mode colouring live here behind one module, so a pixel copy for speed can be added later without changing the file format (decision 6).

Arrives in step 3.
