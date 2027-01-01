# Which library move becomes which game move. time: (frame at 30 a second in the game, how far through the source move) so strikes wind up, snap and settle.
CLIPS = [
    dict(name="combo", **{"from": "ual2:Sword_Regular_Combo"}, chin=10),
    dict(name="idle", **{"from": "ual1:Sword_Idle"}, chin=31), dict(name="run", **{"from": "ual1:Sprint_Loop"}, chin=14), dict(name="walk", **{"from": "ual1:Walk_Loop"}),
    dict(name="jab1", **{"from": "ual2:Sword_Regular_A"}), dict(name="jab2", **{"from": "ual2:Sword_Regular_B"}), dict(name="smash_side", **{"from": "ual2:Sword_Regular_C"}),
    dict(name="punch", **{"from": "ual1:Punch_Cross"}), dict(name="hook", **{"from": "ual2:Melee_Hook"}), dict(name="hurt", **{"from": "ual1:Hit_Chest"}), dict(name="jump", **{"from": "ual1:Jump_Start"}), dict(name="fall", **{"from": "ual1:Jump_Loop"}), dict(name="roll", **{"from": "ual1:Roll"}), dict(name="dance", **{"from": "ual1:Dance_Loop"}), dict(name="lose", **{"from": "ual1:Death01"}), dict(name="block", **{"from": "ual2:Sword_Block"})]
