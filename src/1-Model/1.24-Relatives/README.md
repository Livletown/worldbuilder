# 1.24 Relatives

**What it does.** Makes the family AROUND one or several people of the map: their husband or wife and children, their brothers and sisters, their uncles and aunts, their cousins (`KinRequest` says which ones). Parents and grandparents who are not known are made when a relative needs them: nobody is a cousin without a shared grandparent.

**What it may use / must not do.** May use 1.1, 1.3, 1.9 Characters, 1.10 Generators and 1.21 Main lines (couples and their children). Changes nothing on the map. People of the map keep everything they have; the only thing they may receive is a parent who was not known.

**Why it is built this way.** Descendants are the work of `LineageGenerator` (1.10), which goes down for many generations; this one goes sideways, two generations up at most. The project owner asked for boxes to tick each time, because such families are needed rarely, for one ruler at a time.
