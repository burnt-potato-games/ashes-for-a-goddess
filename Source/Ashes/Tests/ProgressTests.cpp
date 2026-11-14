// AI-assisted: Claude Code, 14.11.2026, Automation tests for progress, save game and brain state (Phase 8). Reviewed by <pending>.
// Run: Automation RunTests Ashes.Progress

#include "CoreMinimal.h"
#include "Misc/AutomationTest.h"
#include "Kismet/GameplayStatics.h"
#include "NPCBrainComponent.h"
#include "Flow/AshesSaveGame.h"
#include "Flow/AshesProgressSubsystem.h"
#include "Engine/GameInstance.h"

#if WITH_DEV_AUTOMATION_TESTS

namespace ProgressTestData
{
	FRelationshipValueDef MakeDef(const TCHAR* Name, int32 Start, int32 MaxInc, int32 MaxDec)
	{
		FRelationshipValueDef Def;
		Def.Name = FName(Name);
		Def.Start = Start;
		Def.MaxIncrease = MaxInc;
		Def.MaxDecrease = MaxDec;
		return Def;
	}

	FCharacterCardRow MakeZafir()
	{
		FCharacterCardRow Card;
		Card.Values = { MakeDef(TEXT("trust"), 20, 8, 8), MakeDef(TEXT("affection"), 10, 8, 8) };
		return Card;
	}

	FValueThresholdRow MakeThreshold(const TCHAR* Value, int32 AtLeast, const TCHAR* UnlockId)
	{
		FValueThresholdRow Row;
		Row.Character = FName(TEXT("zafir"));
		Row.Value = FName(Value);
		Row.AtLeast = AtLeast;
		Row.UnlockId = FName(UnlockId);
		Row.HintLine = TEXT("hint");
		return Row;
	}

	TArray<FValueThresholdRow> MakeThresholds()
	{
		return { MakeThreshold(TEXT("trust"), 25, TEXT("zafir_opens")) };
	}

	UNPCBrainComponent* MakeBrain()
	{
		UNPCBrainComponent* Brain = NewObject<UNPCBrainComponent>();
		Brain->InitFromCard(TEXT("zafir"), MakeZafir(), MakeThresholds());
		return Brain;
	}
}

IMPLEMENT_SIMPLE_AUTOMATION_TEST(FAshesProgressBrainExportImport, "Ashes.Progress.BrainExportImport", EAutomationTestFlags::EditorContext | EAutomationTestFlags::EngineFilter)
bool FAshesProgressBrainExportImport::RunTest(const FString& Parameters)
{
	const FName Trust(TEXT("trust"));
	const FName Affection(TEXT("affection"));

	UNPCBrainComponent* Source = ProgressTestData::MakeBrain();
	int32 Changes = 0;
	Source->OnBrainChanged.AddLambda([&Changes](const UNPCBrainComponent*) { ++Changes; });

	Source->ApplyDelta(Trust, 8); // 28: unlocks zafir_opens
	TestTrue(TEXT("change broadcast"), Changes >= 1);
	const int32 AfterDelta = Changes;
	Source->ApplyDelta(Affection, 0); // no change
	TestEqual(TEXT("no broadcast without change"), Changes, AfterDelta);
	Source->ApplyDelta(Affection, 8);
	Source->LockRoute();
	TestTrue(TEXT("lock broadcast"), Changes > AfterDelta);
	TestTrue(TEXT("unlocked"), Source->IsUnlocked(TEXT("zafir_opens")));

	const FAshesBrainState State = Source->ExportState();

	// Import after init
	UNPCBrainComponent* Target = ProgressTestData::MakeBrain();
	int32 TargetChanges = 0;
	Target->OnBrainChanged.AddLambda([&TargetChanges](const UNPCBrainComponent*) { ++TargetChanges; });
	FAshesBrainState WithUnknown = State;
	WithUnknown.Values.Add(TEXT("bogus"), 55);
	Target->ImportState(WithUnknown);
	TestEqual(TEXT("trust"), Target->GetValue(Trust), Source->GetValue(Trust));
	TestEqual(TEXT("affection"), Target->GetValue(Affection), Source->GetValue(Affection));
	TestFalse(TEXT("unknown value ignored"), Target->HasValue(TEXT("bogus")));
	TestTrue(TEXT("unlock kept"), Target->IsUnlocked(TEXT("zafir_opens")));
	TestTrue(TEXT("route locked"), Target->IsRouteLocked());
	TestEqual(TEXT("import broadcast"), TargetChanges, 1);

	// Import before init: applied right after InitFromCard
	UNPCBrainComponent* Late = NewObject<UNPCBrainComponent>();
	Late->ImportState(State);
	TestFalse(TEXT("not initialized yet"), Late->IsInitialized());
	Late->InitFromCard(TEXT("zafir"), ProgressTestData::MakeZafir(), ProgressTestData::MakeThresholds());
	TestEqual(TEXT("late trust"), Late->GetValue(Trust), Source->GetValue(Trust));
	TestEqual(TEXT("late affection"), Late->GetValue(Affection), Source->GetValue(Affection));
	TestTrue(TEXT("late unlock"), Late->IsUnlocked(TEXT("zafir_opens")));
	TestTrue(TEXT("late route lock"), Late->IsRouteLocked());
	TestTrue(TEXT("late route"), Late->GetRoute() == Source->GetRoute());
	TestEqual(TEXT("character row"), Late->GetCharacterRow(), FName(TEXT("zafir")));

	const FAshesBrainState Again = Late->ExportState();
	TestTrue(TEXT("values equal"), Again.Values.OrderIndependentCompareEqual(State.Values));
	TestEqual(TEXT("unlock count equal"), Again.Unlocked.Num(), State.Unlocked.Num());
	return true;
}

IMPLEMENT_SIMPLE_AUTOMATION_TEST(FAshesProgressTrackBrain, "Ashes.Progress.TrackBrain", EAutomationTestFlags::EditorContext | EAutomationTestFlags::EngineFilter)
bool FAshesProgressTrackBrain::RunTest(const FString& Parameters)
{
	const FName Trust(TEXT("trust"));
	const FName Zafir(TEXT("zafir"));

	UAshesProgressSubsystem* Progress = NewObject<UAshesProgressSubsystem>(NewObject<UGameInstance>());
	UNPCBrainComponent* First = ProgressTestData::MakeBrain();
	Progress->TrackBrain(First);
	Progress->TrackBrain(First); // no double subscription

	FAshesBrainState Stored;
	TestFalse(TEXT("nothing stored before a change"), Progress->GetBrain(Zafir, Stored));

	First->ApplyDelta(Trust, 8);
	TestTrue(TEXT("stored after change"), Progress->GetBrain(Zafir, Stored));
	TestEqual(TEXT("stored trust"), Stored.Values.FindRef(Trust), 28);
	First->ApplyDelta(Trust, 5);
	Progress->GetBrain(Zafir, Stored);
	TestEqual(TEXT("stored again"), Stored.Values.FindRef(Trust), 33);

	// Level reload: a new brain starts from the stored state
	UNPCBrainComponent* Second = ProgressTestData::MakeBrain();
	TestEqual(TEXT("fresh start"), Second->GetValue(Trust), 20);
	Progress->TrackBrain(Second);
	TestEqual(TEXT("restored trust"), Second->GetValue(Trust), 33);
	TestTrue(TEXT("restored unlock"), Second->IsUnlocked(TEXT("zafir_opens")));

	Second->ApplyDelta(Trust, 2);
	Progress->GetBrain(Zafir, Stored);
	TestEqual(TEXT("second brain stores too"), Stored.Values.FindRef(Trust), 35);

	Progress->NewGame();
	TestFalse(TEXT("NewGame clears brains"), Progress->GetBrain(Zafir, Stored));
	TestEqual(TEXT("chapter 1"), Progress->GetChapter(), 1);
	return true;
}

IMPLEMENT_SIMPLE_AUTOMATION_TEST(FAshesProgressSaveRoundTrip, "Ashes.Progress.SaveRoundTrip", EAutomationTestFlags::EditorContext | EAutomationTestFlags::EngineFilter)
bool FAshesProgressSaveRoundTrip::RunTest(const FString& Parameters)
{
	const FName Trust(TEXT("trust"));

	UAshesProgressSubsystem* Progress = NewObject<UAshesProgressSubsystem>(NewObject<UGameInstance>());
	Progress->SetChapter(3);
	TestEqual(TEXT("clamped high"), (Progress->SetChapter(99), Progress->GetChapter()), 7);
	Progress->SetChapter(3);

	UNPCBrainComponent* Zafir = ProgressTestData::MakeBrain();
	Zafir->ApplyDelta(Trust, 8);
	UNPCBrainComponent* Vashir = NewObject<UNPCBrainComponent>();
	FCharacterCardRow VashirCard;
	VashirCard.Values = { ProgressTestData::MakeDef(TEXT("favor"), 30, 6, 6) };
	Vashir->InitFromCard(TEXT("vashir"), VashirCard, {});
	Vashir->ApplyDelta(TEXT("favor"), 6);
	Progress->StoreBrain(TEXT("zafir"), Zafir->ExportState());
	Progress->StoreBrain(TEXT("vashir"), Vashir->ExportState());

	TestTrue(TEXT("clue added"), Progress->AddClue(TEXT("clue_a")));
	TestTrue(TEXT("second clue added"), Progress->AddClue(TEXT("clue_b")));
	TestFalse(TEXT("duplicate clue"), Progress->AddClue(TEXT("clue_a")));
	TestEqual(TEXT("clue count"), Progress->GetClueCount(), 2);
	Progress->Memories = { TEXT("memory one"), TEXT("memory two") };
	Progress->SetPlayerLine(1, TEXT("line one"));
	Progress->SetPlayerLine(2, TEXT("line two"));
	Progress->Chapter2HidingPlace = TEXT("cellar");

	UAshesSaveGame* Save = Progress->MakeSave();
	TestEqual(TEXT("save chapter"), Save->Chapter, 3);
	TestEqual(TEXT("save version"), Save->SaveVersion, 1);

	TArray<uint8> Bytes;
	TestTrue(TEXT("saved to memory"), UGameplayStatics::SaveGameToMemory(Save, Bytes));
	const UAshesSaveGame* Loaded = Cast<UAshesSaveGame>(UGameplayStatics::LoadGameFromMemory(Bytes));
	if (!TestNotNull(TEXT("loaded from memory"), Loaded))
	{
		return false;
	}

	UAshesProgressSubsystem* Fresh = NewObject<UAshesProgressSubsystem>(NewObject<UGameInstance>());
	int32 LoadedCount = 0;
	Fresh->OnProgressLoaded.AddLambda([&LoadedCount]() { ++LoadedCount; });
	Fresh->ApplySave(*Loaded);

	TestEqual(TEXT("OnProgressLoaded fired"), LoadedCount, 1);
	TestEqual(TEXT("chapter"), Fresh->GetChapter(), 3);
	TestTrue(TEXT("clues"), Fresh->GetFoundClues() == Progress->GetFoundClues());
	TestTrue(TEXT("memories"), Fresh->Memories == Progress->Memories);
	TestEqual(TEXT("line 1"), Fresh->GetPlayerLine(1), FString(TEXT("line one")));
	TestEqual(TEXT("line 2"), Fresh->GetPlayerLine(2), FString(TEXT("line two")));
	TestEqual(TEXT("no line 3"), Fresh->GetPlayerLine(3), FString());
	TestEqual(TEXT("hiding place"), Fresh->Chapter2HidingPlace, FName(TEXT("cellar")));

	FAshesBrainState Z, V;
	TestTrue(TEXT("zafir stored"), Fresh->GetBrain(TEXT("zafir"), Z));
	TestTrue(TEXT("vashir stored"), Fresh->GetBrain(TEXT("vashir"), V));
	TestEqual(TEXT("zafir trust"), Z.Values.FindRef(Trust), 28);
	TestTrue(TEXT("zafir unlock"), Z.Unlocked.Contains(TEXT("zafir_opens")));
	TestEqual(TEXT("vashir favor"), V.Values.FindRef(TEXT("favor")), 36);
	return true;
}


// The chapter flow must never overwrite a saved checkpoint from a fresh game instance (review 14.11): it asks IsSessionStarted
IMPLEMENT_SIMPLE_AUTOMATION_TEST(FAshesProgressSession, "Ashes.Progress.SessionAndClueEvent", EAutomationTestFlags::EditorContext | EAutomationTestFlags::EngineFilter)
bool FAshesProgressSession::RunTest(const FString& Parameters)
{
	UAshesProgressSubsystem* Fresh = NewObject<UAshesProgressSubsystem>(NewObject<UGameInstance>());
	TestFalse(TEXT("a fresh instance has no session"), Fresh->IsSessionStarted());
	Fresh->NewGame();
	TestTrue(TEXT("NewGame starts one"), Fresh->IsSessionStarted());

	UAshesProgressSubsystem* Loaded = NewObject<UAshesProgressSubsystem>(NewObject<UGameInstance>());
	UAshesSaveGame* Save = NewObject<UAshesSaveGame>();
	Save->Chapter = 4;
	Loaded->ApplySave(*Save);
	TestTrue(TEXT("a loaded checkpoint starts one"), Loaded->IsSessionStarted());
	TestEqual(TEXT("chapter from the save"), Loaded->GetChapter(), 4);

	int32 Events = 0;
	Fresh->OnClueAdded.AddLambda([&Events](FName) { ++Events; });
	Fresh->AddClue(TEXT("ch1_a"));
	Fresh->AddClue(TEXT("ch1_a"));
	Fresh->AddClue(TEXT("ch1_b"));
	TestEqual(TEXT("one event per new clue"), Events, 2);
	Fresh->OnClueAdded.Clear();
	return true;
}

#endif
