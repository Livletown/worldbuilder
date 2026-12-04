# 2.1 Format and versions

**What it does.** JSON writer and reader, validation with precise error messages, the format version number and the chain of migrations, and the unknown-field keeper.

**What it may use / must not do.** May use: set 1. Does not touch the disk (that is 2.2).

**Why it is built this way.** The version rules (major.minor, migrations, keeping fields it does not understand) let friends on different app versions share maps without losing data.

Arrives in step 1.
