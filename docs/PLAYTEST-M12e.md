# M12e: controllers that drop out

The same game as M12d, with one fix.

- When a Bluetooth controller drops out in a fight, the game now lets go of everything it was holding and pauses, instead of walking the fighter off the stage. A message says which controller it was. Once it answers again, press Start to carry on.
- If Windows gives the controller another number when it comes back, press A on it and it takes its own place again.
- It takes about five seconds of pushing the stick for the game to learn how each controller behaves.
- The game keeps a small list of drop-outs in `saves\controllers.txt`. If it happens again, that file shows what went wrong.

**To stop the drop-outs themselves:** play over a USB cable if you can. Otherwise update the controllers in the Xbox Accessories app, charge them or change their batteries, and disconnect Bluetooth headphones while you play.
