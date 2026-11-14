// AI-assisted: Claude Code, 14.11.2026, runs the chapter flow in the world: chapter card, day, night, key scene, ending, checkpoint, caught (Phase 8). Reviewed by <pending>.

#include "DayNightSubsystem.h"
#include "Ashes.h"
#include "AshesProgressSubsystem.h"
#include "NPCSpawnPoint.h"
#include "AshesFlowTrigger.h"
#include "AshesNPC.h"
#include "SceneDirectorSubsystem.h"
#include "Engine/DataTable.h"
#include "Engine/World.h"
#include "Engine/GameInstance.h"
#include "Engine/PostProcessVolume.h"
#include "Components/LightComponent.h"
#include "EngineUtils.h"
#include "TimerManager.h"
#include "Kismet/GameplayStatics.h"
#include "HAL/IConsoleManager.h"

namespace
{
	const TCHAR* GChaptersPath = TEXT("/Game/Ashes/Data/DT_Chapters.DT_Chapters");

	/** The DT_Chapters row "Ch<N>"; a row with only the number when the table or row is missing yet */
	FChapterRow LoadChapterRow(int32 Chapter)
	{
		if (const UDataTable* Table = LoadObject<UDataTable>(nullptr, GChaptersPath, nullptr, LOAD_Quiet | LOAD_NoWarn))
		{
			if (Table->GetRowStruct() && Table->GetRowStruct()->IsChildOf(FChapterRow::StaticStruct()))
			{
				if (const FChapterRow* Row = Table->FindRow<FChapterRow>(FChapterFlow::MakeChapterTag(Chapter), TEXT("DayNight"), false))
				{
					return *Row;
				}
			}
		}
		UE_LOG(LogAshes, Warning, TEXT("Flow: no DT_Chapters row Ch%d (import Content/Ashes/Data/CSV/DT_Chapters.csv); using defaults"), Chapter);
		FChapterRow Row;
		Row.Chapter = Chapter;
		Row.RequiredClues = Chapter >= 6 ? 0 : 3;
		Row.bCanBeCaught = Chapter <= 5;
		return Row;
	}

	FString PhaseName(EChapterPhase Phase)
	{
		return UEnum::GetDisplayValueAsText(Phase).ToString();
	}
}

void UDayNightSubsystem::OnWorldBeginPlay(UWorld& InWorld)
{
	Super::OnWorldBeginPlay(InWorld);

	if (USceneDirectorSubsystem* Director = InWorld.GetSubsystem<USceneDirectorSubsystem>())
	{
		Director->OnSceneResolved.AddUniqueDynamic(this, &UDayNightSubsystem::HandleSceneResolved);
		Director->OnSceneEnded.AddUniqueDynamic(this, &UDayNightSubsystem::HandleSceneEnded);
		Director->OnCaught.AddUniqueDynamic(this, &UDayNightSubsystem::HandleCaught);
	}

	// The palace (spawn points or flow triggers placed) starts the chapter of the current progress; test maps wait for the console
	bool bFlowLevel = false;
	for (TActorIterator<AActor> It(&InWorld); It && !bFlowLevel; ++It)
	{
		bFlowLevel = It->IsA<ANPCSpawnPoint>() || It->IsA<AAshesFlowTrigger>();
	}
	UAshesProgressSubsystem* Progress = GetProgress();
	if (Progress)
	{
		// The night falls by itself when the chapter's last needed clue is found (technical_design 4.5b)
		TWeakObjectPtr<UDayNightSubsystem> WeakThis(this);
		ClueAddedHandle = Progress->OnClueAdded.AddWeakLambda(this, [WeakThis](FName Clue)
		{
			if (UDayNightSubsystem* Self = WeakThis.Get())
			{
				if (Self->Flow.GetPhase() == EChapterPhase::Day)
				{
					Self->RequestNightfall(false);
				}
			}
		});
	}

	if (!bFlowLevel)
	{
		return;
	}
	// A fresh game instance (the editor's Play, or the game before the menus exist) has no progress yet:
	// continue from the saved checkpoint if there is one, else start a new game. Never overwrite a save with chapter 1.
	bool bSave = true;
	if (Progress && !Progress->IsSessionStarted())
	{
		if (UAshesProgressSubsystem::HasCheckpoint() && Progress->LoadCheckpoint())
		{
			UE_LOG(LogAshes, Log, TEXT("Flow: continuing from the saved checkpoint (Chapter %d); Ashes.Flow.NewGame starts over"), Progress->GetChapter());
			bSave = false;
		}
		else
		{
			Progress->NewGame();
		}
	}
	StartChapter(Progress ? Progress->GetChapter() : 1, bSave);
}

void UDayNightSubsystem::Deinitialize()
{
	if (UWorld* World = GetWorld())
	{
		World->GetTimerManager().ClearTimer(CardTimer);
		World->GetTimerManager().ClearTimer(EndingTimer);
	}
	if (UAshesProgressSubsystem* Progress = GetProgress())
	{
		Progress->OnClueAdded.Remove(ClueAddedHandle);
	}
	Super::Deinitialize();
}

UAshesProgressSubsystem* UDayNightSubsystem::GetProgress() const
{
	const UWorld* World = GetWorld();
	return (World && World->GetGameInstance()) ? World->GetGameInstance()->GetSubsystem<UAshesProgressSubsystem>() : nullptr;
}

void UDayNightSubsystem::StartChapter(int32 Chapter, bool bSaveCheckpoint)
{
	UWorld* World = GetWorld();
	if (!World)
	{
		return;
	}
	World->GetTimerManager().ClearTimer(CardTimer);
	World->GetTimerManager().ClearTimer(EndingTimer);
	bEndingPending = false;

	const int32 Clamped = FMath::Clamp(Chapter, FChapterFlow::FirstChapter, FChapterFlow::LastChapter);
	const FChapterRow Row = LoadChapterRow(Clamped);
	Flow.StartChapter(Clamped, Row);

	// Checkpoint at the start of every chapter (technical_design 8)
	if (UAshesProgressSubsystem* Progress = GetProgress())
	{
		Progress->SetChapter(Clamped);
		if (bSaveCheckpoint)
		{
			Progress->SaveCheckpoint();
		}
	}

	UE_LOG(LogAshes, Log, TEXT("Flow: Chapter %d \"%s\" starts (card %.0f s)"), Clamped, *Row.Title, ChapterCardSeconds);
	OnChapterCard.Broadcast(Clamped, Row.Title, Row.Verse);
	PhaseChanged();

	TWeakObjectPtr<UDayNightSubsystem> WeakThis(this);
	World->GetTimerManager().SetTimer(CardTimer, FTimerDelegate::CreateLambda([WeakThis]()
	{
		if (UDayNightSubsystem* Self = WeakThis.Get())
		{
			Self->Flow.FinishChapterCard();
			Self->PhaseChanged();
		}
	}), ChapterCardSeconds, false);
}

bool UDayNightSubsystem::RequestNightfall(bool bPlayerChoice)
{
	const UAshesProgressSubsystem* Progress = GetProgress();
	const int32 Clues = Progress ? Progress->GetClueCount() : 0;
	if (!Flow.Nightfall(Clues, bPlayerChoice))
	{
		UE_LOG(LogAshes, Log, TEXT("Flow: no nightfall yet (phase %s, clues %d of %d)"), *PhaseName(Flow.GetPhase()), Clues, Flow.GetRow().RequiredClues);
		return false;
	}
	UE_LOG(LogAshes, Log, TEXT("Flow: the bell rings, night falls (%s)"), bPlayerChoice ? TEXT("the player chose to perform") : TEXT("clues found"));
	OnNightfall.Broadcast();
	PhaseChanged();
	return true;
}

void UDayNightSubsystem::FinishDance()
{
	if (Flow.GetPhase() != EChapterPhase::Night)
	{
		return;
	}
	Flow.FinishDance();
	PhaseChanged();
}

void UDayNightSubsystem::FinishSpiritWalk()
{
	if (Flow.GetPhase() != EChapterPhase::SpiritWalk)
	{
		return;
	}
	Flow.FinishSpiritWalk();
	bEndingPending = true;
	HandleSceneEnded(); // no conversation to wait for
	PhaseChanged();
}

void UDayNightSubsystem::HandleSceneResolved(bool bFull)
{
	const USceneDirectorSubsystem* Director = GetWorld() ? GetWorld()->GetSubsystem<USceneDirectorSubsystem>() : nullptr;
	const FName Scene = Director ? Director->GetSceneRow() : NAME_None;
	if (!Flow.ResolveKeyScene(Scene))
	{
		return; // not this chapter's key scene, or not its time yet
	}
	UE_LOG(LogAshes, Log, TEXT("Flow: key scene %s resolved (%s)"), *Scene.ToString(), bFull ? TEXT("full") : TEXT("weaker"));
	if (Flow.GetPhase() == EChapterPhase::Ending)
	{
		bEndingPending = true; // the in-engine ending starts when the player leaves the conversation
	}
	PhaseChanged();
}

void UDayNightSubsystem::HandleSceneEnded()
{
	UWorld* World = GetWorld();
	if (!World)
	{
		return;
	}
	if (bCaughtPending)
	{
		bCaughtPending = false;
		Caught(); // the player has left the conversation in which Sahra was caught
		return;
	}
	ApplyToWorld(); // the character just talked to may now go to its place for this phase
	if (!bEndingPending)
	{
		return;
	}
	bEndingPending = false;
	UE_LOG(LogAshes, Log, TEXT("Flow: in-engine ending (%.0f s)"), EndingSeconds);

	TWeakObjectPtr<UDayNightSubsystem> WeakThis(this);
	World->GetTimerManager().SetTimer(EndingTimer, FTimerDelegate::CreateLambda([WeakThis]()
	{
		UDayNightSubsystem* Self = WeakThis.Get();
		if (!Self)
		{
			return;
		}
		Self->Flow.FinishEnding();
		if (Self->Flow.IsReadyForNextChapter())
		{
			Self->StartChapter(Self->Flow.GetChapter() + 1);
		}
		else
		{
			UE_LOG(LogAshes, Log, TEXT("Flow: the story is over (epilogue and credits come in Phases 14-15)"));
			Self->PhaseChanged();
		}
	}), EndingSeconds, false);
}

void UDayNightSubsystem::HandleCaught()
{
	Caught();
}

void UDayNightSubsystem::Caught()
{
	if (!Flow.CanBeCaught())
	{
		UE_LOG(LogAshes, Log, TEXT("Flow: caught ignored (Chapter %d, phase %s cannot be lost)"), Flow.GetChapter(), *PhaseName(Flow.GetPhase()));
		return;
	}
	const USceneDirectorSubsystem* Director = GetWorld() ? GetWorld()->GetSubsystem<USceneDirectorSubsystem>() : nullptr;
	if (Director && Director->IsSceneActive())
	{
		UE_LOG(LogAshes, Log, TEXT("Flow: caught; back to the checkpoint when the conversation closes"));
		bCaughtPending = true;
		return;
	}
	UAshesProgressSubsystem* Progress = GetProgress();
	if (!Progress || !Progress->LoadCheckpoint())
	{
		UE_LOG(LogAshes, Warning, TEXT("Flow: caught, but there is no checkpoint; restarting the chapter in place"));
		StartChapter(Flow.GetChapter());
		return;
	}
	UE_LOG(LogAshes, Log, TEXT("Flow: caught: back to the Chapter %d checkpoint"), Progress->GetChapter());
	ReloadLevel();
}

void UDayNightSubsystem::NewGame()
{
	if (UAshesProgressSubsystem* Progress = GetProgress())
	{
		Progress->NewGame();
	}
	UE_LOG(LogAshes, Log, TEXT("Flow: new game"));
	ReloadLevel();
}

bool UDayNightSubsystem::Continue()
{
	UAshesProgressSubsystem* Progress = GetProgress();
	if (!Progress || !Progress->LoadCheckpoint())
	{
		UE_LOG(LogAshes, Warning, TEXT("Flow: no checkpoint to continue from"));
		return false;
	}
	UE_LOG(LogAshes, Log, TEXT("Flow: continue from Chapter %d"), Progress->GetChapter());
	ReloadLevel();
	return true;
}

void UDayNightSubsystem::ReloadLevel()
{
	if (UWorld* World = GetWorld())
	{
		// The progress lives in the game instance; the reloaded level starts the chapter from it
		UGameplayStatics::OpenLevel(World, FName(*UGameplayStatics::GetCurrentLevelName(World, true)));
	}
}

void UDayNightSubsystem::PhaseChanged()
{
	ApplyToWorld();
	UE_LOG(LogAshes, Log, TEXT("Flow: %s"), *GetStatusText());
	OnPhaseChanged.Broadcast(Flow.GetPhase());
	OnGoalChanged.Broadcast(Flow.GetGoalLine());
}

void UDayNightSubsystem::ApplyToWorld()
{
	UWorld* World = GetWorld();
	if (!World || Flow.GetPhase() == EChapterPhase::None)
	{
		return;
	}

	// 1) Tagged dressing and lights: "Ch<N>" (only in those chapters), "Day" / "Night"
	const FName DayTag(TEXT("Day"));
	const FName NightTag(TEXT("Night"));
	for (TActorIterator<AActor> It(World); It; ++It)
	{
		AActor* Actor = *It;
		if (Actor->Tags.Num() == 0 || Actor->IsA<ANPCSpawnPoint>() || Actor->IsA<AAshesNPC>() || Cast<APawn>(Actor))
		{
			continue;
		}
		bool bRelevant = false;
		for (const FName& Tag : Actor->Tags)
		{
			const FString Name = Tag.ToString();
			bRelevant |= Tag == DayTag || Tag == NightTag || (Name.Len() > 2 && Name.StartsWith(TEXT("Ch")) && Name.Mid(2).IsNumeric());
		}
		if (!bRelevant)
		{
			continue;
		}
		const bool bVisible = Flow.IsTagVisible(Actor->Tags);
		if (APostProcessVolume* Volume = Cast<APostProcessVolume>(Actor))
		{
			Volume->bEnabled = bVisible;
			continue;
		}
		Actor->SetActorHiddenInGame(!bVisible);
		Actor->SetActorEnableCollision(bVisible);
		TArray<ULightComponent*> Lights;
		Actor->GetComponents(Lights);
		for (ULightComponent* Light : Lights)
		{
			Light->SetVisibility(bVisible);
		}
	}

	// 2) Characters: to their spawn point for this chapter and phase ("Ch<N>.Day" / "Ch<N>.Night")
	if (Flow.GetPhase() == EChapterPhase::ChapterCard || Flow.GetPhase() == EChapterPhase::Finished)
	{
		return; // keep them where they are while the card shows
	}
	const FName SpawnTag = FChapterFlow::MakeSpawnTag(Flow.GetChapter(), Flow.IsNight());
	TMap<FName, ANPCSpawnPoint*> PointFor;
	TSet<FName> HasAnyPoint;
	for (TActorIterator<ANPCSpawnPoint> It(World); It; ++It)
	{
		HasAnyPoint.Add(It->CharacterRow);
		if (It->ActorHasTag(SpawnTag))
		{
			PointFor.Add(It->CharacterRow, *It);
		}
	}
	const USceneDirectorSubsystem* Director = World->GetSubsystem<USceneDirectorSubsystem>();
	const AAshesNPC* Talking = Director ? Director->GetCurrentNpc() : nullptr;
	for (TActorIterator<AAshesNPC> It(World); It; ++It)
	{
		AAshesNPC* Npc = *It;
		if (!HasAnyPoint.Contains(Npc->CharacterRowName) || Npc == Talking)
		{
			continue; // not placed by the flow (test maps), or in a conversation right now (placed when it ends)
		}
		ANPCSpawnPoint* const* Point = PointFor.Find(Npc->CharacterRowName);
		const bool bHere = Point != nullptr;
		Npc->SetActorHiddenInGame(!bHere);
		Npc->SetActorEnableCollision(bHere);
		if (bHere)
		{
			Npc->SetActorLocationAndRotation((*Point)->GetActorLocation(), (*Point)->GetActorRotation(), false, nullptr, ETeleportType::TeleportPhysics);
			if (!(*Point)->SceneRow.IsNone())
			{
				Npc->SceneRowName = (*Point)->SceneRow;
			}
		}
	}
}

FString UDayNightSubsystem::GetStatusText() const
{
	const UAshesProgressSubsystem* Progress = GetProgress();
	TArray<FString> Resolved;
	for (const FName& Scene : Flow.GetResolvedKeyScenes())
	{
		Resolved.Add(Scene.ToString());
	}
	return FString::Printf(TEXT("Chapter %d, phase %s, %s, goal \"%s\", clues %d of %d, key scenes [%s] of \"%s\"%s"),
		Flow.GetChapter(), *PhaseName(Flow.GetPhase()), Flow.IsNight() ? TEXT("night") : TEXT("day"), *Flow.GetGoalLine(),
		Progress ? Progress->GetClueCount() : 0, Flow.GetRow().RequiredClues, *FString::Join(Resolved, TEXT(", ")), *Flow.GetRow().KeyScenes,
		Flow.CanBeCaught() ? TEXT(", can be caught") : TEXT(""));
}

// Debug: drive the chapter flow from the console (until the menus, dance and spirit walk exist)
static UDayNightSubsystem* GetFlowFor(UWorld* World)
{
	return World ? World->GetSubsystem<UDayNightSubsystem>() : nullptr;
}

static FAutoConsoleCommandWithWorldAndArgs GAshesFlowStart(
	TEXT("Ashes.Flow.Start"), TEXT("Starts a chapter at its card (saves the checkpoint). Usage: Ashes.Flow.Start [chapter, default 1]"),
	FConsoleCommandWithWorldAndArgsDelegate::CreateLambda([](const TArray<FString>& Args, UWorld* World)
	{
		if (UDayNightSubsystem* Flow = GetFlowFor(World)) { Flow->StartChapter(Args.Num() ? FCString::Atoi(*Args[0]) : 1); }
	}));

static FAutoConsoleCommandWithWorldAndArgs GAshesFlowStatus(
	TEXT("Ashes.Flow.Status"), TEXT("Logs the chapter, phase, goal line and clues"),
	FConsoleCommandWithWorldAndArgsDelegate::CreateLambda([](const TArray<FString>& Args, UWorld* World)
	{
		if (const UDayNightSubsystem* Flow = GetFlowFor(World)) { UE_LOG(LogAshes, Display, TEXT("Flow status: %s"), *Flow->GetStatusText()); }
	}));

static FAutoConsoleCommandWithWorldAndArgs GAshesFlowNightfall(
	TEXT("Ashes.Flow.Nightfall"), TEXT("Night falls: 'Ashes.Flow.Nightfall' = Go to perform (always); 'Ashes.Flow.Nightfall clues' = only if the clues are found"),
	FConsoleCommandWithWorldAndArgsDelegate::CreateLambda([](const TArray<FString>& Args, UWorld* World)
	{
		if (UDayNightSubsystem* Flow = GetFlowFor(World)) { Flow->RequestNightfall(!(Args.Num() && Args[0].Equals(TEXT("clues"), ESearchCase::IgnoreCase))); }
	}));

static FAutoConsoleCommandWithWorldAndArgs GAshesFlowDance(
	TEXT("Ashes.Flow.DanceDone"), TEXT("Placeholder: the night's dance is over -> key scene"),
	FConsoleCommandWithWorldAndArgsDelegate::CreateLambda([](const TArray<FString>& Args, UWorld* World)
	{
		if (UDayNightSubsystem* Flow = GetFlowFor(World)) { Flow->FinishDance(); }
	}));

static FAutoConsoleCommandWithWorldAndArgs GAshesFlowEmbers(
	TEXT("Ashes.Flow.EmbersDone"), TEXT("Placeholder: Chapter 7's spirit walk is over -> ending"),
	FConsoleCommandWithWorldAndArgsDelegate::CreateLambda([](const TArray<FString>& Args, UWorld* World)
	{
		if (UDayNightSubsystem* Flow = GetFlowFor(World)) { Flow->FinishSpiritWalk(); }
	}));

static FAutoConsoleCommandWithWorldAndArgs GAshesFlowCaught(
	TEXT("Ashes.Flow.Caught"), TEXT("Sahra is caught: back to the chapter's checkpoint (Chapters 1-5)"),
	FConsoleCommandWithWorldAndArgsDelegate::CreateLambda([](const TArray<FString>& Args, UWorld* World)
	{
		if (UDayNightSubsystem* Flow = GetFlowFor(World)) { Flow->Caught(); }
	}));

static FAutoConsoleCommandWithWorldAndArgs GAshesFlowNewGame(
	TEXT("Ashes.Flow.NewGame"), TEXT("Starts over: clears the progress and reloads the level at Chapter 1 (its start replaces the saved checkpoint)"),
	FConsoleCommandWithWorldAndArgsDelegate::CreateLambda([](const TArray<FString>& Args, UWorld* World)
	{
		if (UDayNightSubsystem* Flow = GetFlowFor(World)) { Flow->NewGame(); }
	}));

static FAutoConsoleCommandWithWorldAndArgs GAshesFlowContinue(
	TEXT("Ashes.Flow.Continue"), TEXT("Loads the checkpoint and reloads the level"),
	FConsoleCommandWithWorldAndArgsDelegate::CreateLambda([](const TArray<FString>& Args, UWorld* World)
	{
		if (UDayNightSubsystem* Flow = GetFlowFor(World)) { Flow->Continue(); }
	}));
