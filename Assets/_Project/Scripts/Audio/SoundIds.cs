// AI-assisted: Claude Code, 11.12.2026, names of Tuana's sound effects in Assets/_Project/Audio/Resources/UI, one per group of variants (Phase 19 Audio pass, part 1). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, comment: the remakes are in Resources/Sound. Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, the sunrise, title drop and gate light sounds (polish list B1, B2). Reviewed by: pending.
namespace Ashes.Audio
{
    /// <summary>
    /// Resources paths of Tuana's sounds (Assets/_Project/Audio/Resources/UI/...), without the variant number:
    /// "S_UI_Click" stands for S_UI_Click_01, _02 and _03 (SoundBank picks one). The files stay where Tuana put them;
    /// only these names point at them. AudioTests checks that every name here finds at least one clip.
    /// </summary>
    public static class SoundIds
    {
        // AI-assisted: Codex, 21.12.2026, follow the renamed handmade audio folder. Reviewer pending.
        private const string Shore = "Shore_HandmadeSFX/";
        public const string ShoreWind = Shore + "Wind_Loop";
        public const string ShoreRipples = Shore + "Ripples_Surf_Loop";
        public const string ShoreWaterStep = Shore + "Water_Step";
        public const string ShoreSandStep = Shore + "Sand_Step";
        public const string ShorePebbleStep = Shore + "Pebble_Step";

        private const string Core = "UI/01_Core_Buttons_Conversation/";
        private const string Notices = "UI/02_Notices_GoalLine/";
        private const string Ambience = "UI/03_Ambience_Wind_Desert/";
        private const string Pause = "UI/03_PauseMenu_Astrolabe/";
        private const string Map = "UI/04_PalaceMap/";
        private const string World = "UI/04_World_Fire_Water/";
        private const string Journal = "UI/05_RumorJournal/";
        private const string Reveal = "UI/06_ChapterReveal/";
        private const string Steps = "UI/06_Footsteps_Foley/";
        private const string Night = "UI/07_NightSurvived/";
        private const string Voices = "UI/07_Voices_Crowd/";
        private const string Bells = "UI/08_Bells_Shimmer_Magic/";
        private const string Celestial = "UI/09_Celestial_Transitions/";
        private const string Knife = "UI/10_Knife_Fight/";
        private const string Clues = "UI/11_Clues_Magic_Chimes/";
        private const string Stealth = "UI/12_Stealth_Suspicion/";
        private const string Dance = "UI/13_Dance_SFX/";
        private const string Doors = "UI/14_Doors/";
        private const string Clothes = "UI/15_Clothes/";
        private const string Huh = "UI/16_Huh_Reactions/";

        // 01 Core buttons and conversation
        public const string UiBack = Core + "S_UI_Back";
        public const string UiClick = Core + "S_UI_Click";
        public const string UiConfirm = Core + "S_UI_Confirm";
        public const string ConversationClose = Core + "S_UI_Conversation_Close";
        public const string ConversationOpen = Core + "S_UI_Conversation_Open";
        public const string UiHover = Core + "S_UI_Hover";
        public const string KeyHintClick = Core + "S_UI_KeyHint_Click";
        public const string UiLocked = Core + "S_UI_Locked";
        public const string QuitConfirm = Core + "S_UI_Quit_Confirm";
        public const string ReplyWord = Core + "S_UI_ReplyWord";
        public const string Send = Core + "S_UI_Send";
        public const string UiSlider = Core + "S_UI_Slider";
        public const string TextAdvance = Core + "S_UI_Text_Advance";
        public const string ThinkingLoop = Core + "S_UI_Thinking_Loop";
        public const string UiToggle = Core + "S_UI_Toggle";
        public const string Typing = Core + "S_UI_Typing";

        // 02 Notices and goal line
        public const string GoalAnnounce = Notices + "S_Goal_Announce";
        public const string NoticeBadge = Notices + "S_Notice_Badge";
        public const string NoticeDissolve = Notices + "S_Notice_Dissolve";
        public const string NoticeIn = Notices + "S_Notice_In";

        // 03 Ambience (loops)
        public const string AmbCh7Ghost = Ambience + "S_Amb_Ch7_Ghost_Loop";
        public const string AmbDancersDay = Ambience + "S_Amb_DancersQuarters_Day_Loop";
        public const string AmbDancersNight = Ambience + "S_Amb_DancersQuarters_Night_Loop";
        public const string AmbDesertWind = Ambience + "S_Amb_DesertWind_Loop";
        public const string AmbGardenDay = Ambience + "S_Amb_Garden_Day_Loop";
        public const string AmbGardenNight = Ambience + "S_Amb_Garden_Night_Loop";
        public const string AmbGuardPostDay = Ambience + "S_Amb_GuardPost_Day_Loop";
        public const string AmbGuardPostNight = Ambience + "S_Amb_GuardPost_Night_Loop";
        public const string AmbKingsChamber = Ambience + "S_Amb_KingsChamber_Loop";
        public const string AmbMysticDesert = Ambience + "S_Amb_MysticDesert_Loop";
        public const string AmbPrologueFire = Ambience + "S_Amb_Prologue_Fire_Loop";
        public const string AmbRooftopDay = Ambience + "S_Amb_Rooftop_Day_Loop";
        public const string AmbRooftopNight = Ambience + "S_Amb_Rooftop_Night_Loop";
        public const string AmbThroneHallDay = Ambience + "S_Amb_ThroneHall_Day_Loop";
        public const string AmbThroneHallNight = Ambience + "S_Amb_ThroneHall_Night_Loop";
        public const string AmbWindSoft = Ambience + "S_Amb_Wind_Soft";

        // 03 Pause menu and astrolabe
        public const string AstrolabeNeedle = Pause + "S_UI_Astrolabe_Needle";
        public const string AstrolabeRings = Pause + "S_UI_Astrolabe_Rings";
        public const string CrescentHover = Pause + "S_UI_Crescent_Hover";
        public const string CrescentHoverDanger = Pause + "S_UI_Crescent_Hover_Danger";
        public const string PausePage = Pause + "S_UI_Page";
        public const string PauseClose = Pause + "S_UI_Pause_Close";
        public const string PauseOpen = Pause + "S_UI_Pause_Open";

        // 04 Palace map
        public const string MapClose = Map + "S_UI_Map_Close";
        public const string MapOpen = Map + "S_UI_Map_Open";
        public const string MapPinHover = Map + "S_UI_Map_Pin_Hover";
        public const string MapPinSealed = Map + "S_UI_Map_Pin_Sealed";
        public const string MapYouAreHere = Map + "S_UI_Map_YouAreHere";

        // 04 World: fire and water (loops), sand gusts
        public const string FireBowlLoop = World + "S_Fire_Bowl_Loop";
        public const string FireBrazierLoop = World + "S_Fire_Brazier_Loop";
        public const string FireLanternLoop = World + "S_Fire_Lantern_Loop";
        public const string FountainLoop = World + "S_Fountain_Loop";
        public const string SandGust = World + "S_Sand_Gust";
        public const string WaterBasinLoop = World + "S_Water_Basin_Loop";

        // 05 Rumor journal
        public const string JournalClose = Journal + "S_UI_Journal_Close";
        public const string JournalLetter = Journal + "S_UI_Journal_Letter";
        public const string JournalNewSeal = Journal + "S_UI_Journal_NewSeal";
        public const string JournalOpen = Journal + "S_UI_Journal_Open";
        public const string JournalScroll = Journal + "S_UI_Journal_Scroll";
        public const string JournalTab = Journal + "S_UI_Journal_Tab";

        // 06 Chapter reveal
        public const string RevealHorizon = Reveal + "S_Reveal_Horizon";
        public const string RevealStars = Reveal + "S_Reveal_Stars";
        public const string RevealTitle = Reveal + "S_Reveal_Title";

        // 06 Footsteps and foley
        public const string AnkletJingle = Steps + "S_Anklet_Jingle";
        public const string GuardArmor = Steps + "S_Guard_Armor";
        public const string StepFemaleSand = Steps + "S_Step_Female_Sand";
        public const string StepFemaleStone = Steps + "S_Step_Female_Stone";
        public const string StepFemaleWood = Steps + "S_Step_Female_Wood";
        public const string StepGuardStone = Steps + "S_Step_Guard_Stone";
        public const string StepGuardWood = Steps + "S_Step_Guard_Wood";
        public const string StepMaleSand = Steps + "S_Step_Male_Sand";
        public const string StepMaleStone = Steps + "S_Step_Male_Stone";
        public const string StepMaleWood = Steps + "S_Step_Male_Wood";
        public const string StepSahraDance = Steps + "S_Step_Sahra_Dance";
        public const string StepSahraSandRun = Steps + "S_Step_Sahra_Sand_Run";
        public const string StepSahraSandWalk = Steps + "S_Step_Sahra_Sand_Walk";
        public const string StepSahraStairs = Steps + "S_Step_Sahra_Stairs";
        public const string StepSahraStoneRun = Steps + "S_Step_Sahra_Stone_Run";
        public const string StepSahraStoneWalk = Steps + "S_Step_Sahra_Stone_Walk";

        // 07 Night survived
        public const string NightDim = Night + "S_Night_Dim";
        public const string NightGlow = Night + "S_Night_Glow";

        // 07 Voices and crowd
        public const string BarkMurmurFemale = Voices + "S_Bark_Murmur_Female";
        public const string BarkMurmurMale = Voices + "S_Bark_Murmur_Male";
        public const string CrowdMurmurCourt = Voices + "S_Crowd_Murmur_Court";
        public const string CrowdMurmurSmall = Voices + "S_Crowd_Murmur_Small";
        public const string FemaleChuckle = Voices + "S_Voice_Female_Chuckle";
        public const string FemaleLaugh = Voices + "S_Voice_Female_Laugh";
        public const string FemaleSigh = Voices + "S_Voice_Female_Sigh";
        public const string MaleChuckle = Voices + "S_Voice_Male_Chuckle";
        public const string MaleLaugh = Voices + "S_Voice_Male_Laugh";
        public const string MaleSigh = Voices + "S_Voice_Male_Sigh";
        public const string TalkFemaleBright = Voices + "S_Voice_Talk_FemaleBright";
        public const string TalkFemaleWarm = Voices + "S_Voice_Talk_FemaleWarm";
        public const string TalkMaleDeep = Voices + "S_Voice_Talk_MaleDeep";
        public const string TalkMaleLight = Voices + "S_Voice_Talk_MaleLight";

        // 08 Bells, shimmer and magic
        public const string BellAfternoon = Bells + "S_Bell_Afternoon";
        public const string BellDusk = Bells + "S_Bell_Dusk";
        public const string BellMidnight = Bells + "S_Bell_Midnight";
        public const string BellNightfall = Bells + "S_Bell_Nightfall";
        public const string BellsCopper = Bells + "S_Bells_Copper";
        public const string BellsDreamy = Bells + "S_Bells_Dreamy";
        public const string BellsLib = Bells + "S_Bells_Lib";
        public const string EmberIdle = Bells + "S_Ember_Idle";
        public const string EmberPickup = Bells + "S_Ember_Pickup";
        public const string FireRedToGold = Bells + "S_Fire_RedToGold";
        public const string MagicGlow = Bells + "S_Magic_Glow";
        public const string PhoenixRise = Bells + "S_Phoenix_Rise";
        public const string Shine = Bells + "S_Shine";

        // 09 Celestial transitions
        public const string DeathSilence = Celestial + "S_Death_Silence";
        public const string MotionAstrolabeIris = Celestial + "S_Motion_AstrolabeIris";
        public const string MotionEclipse = Celestial + "S_Motion_Eclipse";
        public const string MotionEmberBurn = Celestial + "S_Motion_EmberBurn";
        public const string MotionLoadingBurst = Celestial + "S_Motion_Loading_Burst";
        public const string MotionLoadingLoop = Celestial + "S_Motion_Loading_Loop";
        public const string MotionOpening = Celestial + "S_Motion_Opening";
        public const string MotionOpeningLoop = Celestial + "S_Motion_Opening_Loop";
        public const string NightSeal = Celestial + "S_Night_Seal";
        public const string SpiritWake = Celestial + "S_Spirit_Wake";
        public const string StingerChapterEnd = Celestial + "S_Stinger_ChapterEnd";
        // Made for the Opening (Resources/Sound/Opening, 14.12.2026)
        public const string MoonAppear = "Sound/Opening/S_Moon_Appear";
        public const string TitleAppear = "Sound/Opening/S_Title_Appear";
        /// <summary>The sun rising in the opening and the epilogue: a piano chord and the scale climbing (made 15.12.2026).</summary>
        public const string SunRise = "Sound/Opening/S_Sun_Rise";
        /// <summary>"Ashes for a Goddess" at the end of the epilogue: a deep chord, a soft blow, bells.</summary>
        public const string TitleDrop = "Sound/Cutscene/S_Title_Drop";
        /// <summary>The prologue's gate opening into light.</summary>
        public const string GateLight = "Sound/Cutscene/S_Gate_Light";
        public const string StingerChapterReveal = Celestial + "S_Stinger_ChapterReveal";

        // 10 Knife
        public const string BladeHit = Knife + "S_Blade_Hit";
        public const string KnifeDraw = Knife + "S_Knife_Draw";
        public const string KnifeDrop = Knife + "S_Knife_Drop";
        public const string KnifeFolding = Knife + "S_Knife_Folding";
        public const string KnifeHide = Knife + "S_Knife_Hide";
        public const string KnifeScrape = Knife + "S_Knife_Scrape";
        public const string KnifeSteal = Knife + "S_Knife_Steal";

        // 11 Clues and chimes
        public const string ChapterCard = Clues + "S_Chapter_Card";
        public const string ClueNew = Clues + "S_Clue_New";
        public const string FavorKing = Clues + "S_Favor_King";
        public const string ObjectiveDone = Clues + "S_Objective_Done";
        public const string QuestionNew = Clues + "S_Question_New";
        public const string SecretOverheard = Clues + "S_Secret_Overheard";

        // 12 Stealth and suspicion
        public const string RestrictedEnter = Stealth + "S_Restricted_Enter";
        public const string StingerCaught = Stealth + "S_Stinger_Caught";
        public const string SuspicionClear = Stealth + "S_Suspicion_Clear";
        public const string SuspicionRise = Stealth + "S_Suspicion_Rise";
        public const string SuspicionWatched = Stealth + "S_Suspicion_Watched";

        // 13 Dance
        public const string DanceResultGood = Dance + "Applause/S_Dance_Result_Good";
        public const string DanceResultMid = Dance + "Applause/S_Dance_Result_Mid";
        public const string DanceBoardIn = Dance + "S_Dance_Board_In";
        public const string DanceCountdown = Dance + "S_Dance_Countdown";
        public const string DanceHitGood = Dance + "S_Dance_Hit_Good";
        public const string DanceHitPerfect = Dance + "S_Dance_Hit_Perfect";
        public const string DanceMiss = Dance + "S_Dance_Miss";
        public const string DancePause = Dance + "S_Dance_Pause";
        public const string DanceResultBad = Dance + "S_Dance_Result_Bad";

        // 14 Doors
        public const string DoorClose = Doors + "S_Door_Close";
        public const string DoorKnock = Doors + "S_Door_Knock";
        public const string DoorLocked = Doors + "S_Door_Locked";
        public const string DoorOpen = Doors + "S_Door_Open";
        public const string DoorShut = Doors + "S_Door_Shut";
        public const string DoorUnlockOpen = Doors + "S_Door_Unlock_Open";
        public const string GateOpen = Doors + "S_Gate_Open";
        public const string GateShut = Doors + "S_Gate_Shut";
        public const string GateUnlockOpen = Doors + "S_Gate_Unlock_Open";
        public const string WardrobeClose = Doors + "S_Wardrobe_Close";
        public const string WardrobeOpen = Doors + "S_Wardrobe_Open";

        // 15 Clothes
        public const string ClothSilk = Clothes + "S_Cloth_Silk";
        public const string HideEnter = Clothes + "S_Hide_Enter";
        public const string HideExit = Clothes + "S_Hide_Exit";
        public const string OutfitChange = Clothes + "S_Outfit_Change";

        // 16 Reactions
        public const string GuardNotice = Huh + "S_Voice_Guard_Notice";
        /// <summary>Being caught. Merve 11.12 found Tuana's caught stinger too cartoony; the "death silence" swell is used
        /// until a remake named S_Caught (under Resources/Sound/) replaces it.</summary>
        public static string CaughtCue => SoundBank.IsRemade("S_Caught") ? "S_Caught" : DeathSilence;

        /// <summary>Clicking on to the next line: a quiet paper brush (Merve did not like the text-advance tick).
        /// Other options by name: PausePage (a page), ClothSilk (silk), ReplyWord (a tiny tick).</summary>
        public const string LineClick = Journal + "S_UI_Journal_Scroll";

        public const string HuhOffended = Huh + "S_Voice_Huh_Offended";
        public const string HuhRelief = Huh + "S_Voice_Huh_Relief";
        public const string HuhSurprised = Huh + "S_Voice_Huh_Surprised";

        /// <summary>Every name above (the test checks each finds a clip).</summary>
        public static string[] All()
        {
            var list = new System.Collections.Generic.List<string>();
            foreach (System.Reflection.FieldInfo f in typeof(SoundIds).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
                if (f.IsLiteral && f.FieldType == typeof(string)) list.Add((string)f.GetRawConstantValue());
            return list.ToArray();
        }
    }
}
