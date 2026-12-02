# Editable Cooldown Recipe

Import **Cooldown Recipe** from PortalFlow Xerox in Package Manager. Open an editable Udon Graph asset under Assets, then choose **Xerox Find** and search for **editable cooldown**. Select the imported XeroxCooldownRecipe asset, set a duration, and review the new local names before inserting.

The result includes an ordinary Custom Event you can call to enter the cooldown. Connect a stock Send Custom Event from your own interaction. Each insertion creates its own busy flag and reset event. The delayed event is scheduled while the current flow continues. The graph stores the inserted stock nodes and remains editable after removing the source sample or Xerox.

Use separate entry events to test three- and six-second copies side by side. The Unity log identifies which entry was accepted or reset.

