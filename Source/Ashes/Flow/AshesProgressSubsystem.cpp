// AI-assisted: Claude Code, 14.11.2026, game progress that survives level loads and the checkpoint save (Phase 8); session flag and clue event (14.11.2026). Reviewed by <pending>.

#include "AshesProgressSubsystem.h"
#include "AshesSaveGame.h"
#include "Ashes.h"
#include "Kismet/GameplayStatics.h"

void UAshesProgressSubsystem::NewGame()
{
	Chapter = 1;
	Brains.Empty();
	FoundClues.Empty();
	Memories.Empty();
	PlayerLines.Empty();
	Chapter2HidingPlace = NAME_None;
	bSessionStarted = true;
	OnProgressLoaded.Broadcast();
}

void UAshesProgressSubsystem::SetChapter(int32 NewChapter)
{
	Chapter = FMath::Clamp(NewChapter, 1, 7);
}

void UAshesProgressSubsystem::StoreBrain(FName CharacterRow, const FAshesBrainState& State)
{
	if (!CharacterRow.IsNone())
	{
		Brains.Add(CharacterRow, State);
	}
}

bool UAshesProgressSubsystem::GetBrain(FName CharacterRow, FAshesBrainState& Out) const
{
	if (const FAshesBrainState* Found = Brains.Find(CharacterRow))
	{
		Out = *Found;
		return true;
	}
	return false;
}

void UAshesProgressSubsystem::TrackBrain(UNPCBrainComponent* Brain)
{
	if (!Brain)
	{
		return;
	}

	FAshesBrainState Stored;
	if (GetBrain(Brain->GetCharacterRow(), Stored))
	{
		Brain->ImportState(Stored);
	}

	// Drop dead entries, then avoid a second subscription for the same brain
	for (auto It = Tracked.CreateIterator(); It; ++It)
	{
		if (!It->IsValid())
		{
			It.RemoveCurrent();
		}
	}
	bool bAlreadyTracked = false;
	Tracked.Add(Brain, &bAlreadyTracked);
	if (bAlreadyTracked)
	{
		return;
	}

	Brain->OnBrainChanged.AddWeakLambda(this, [this](const UNPCBrainComponent* Changed)
	{
		if (Changed)
		{
			StoreBrain(Changed->GetCharacterRow(), Changed->ExportState());
		}
	});
}

bool UAshesProgressSubsystem::AddClue(FName Clue)
{
	if (Clue.IsNone() || FoundClues.Contains(Clue))
	{
		return false;
	}
	FoundClues.Add(Clue);
	OnClueAdded.Broadcast(Clue);
	return true;
}

void UAshesProgressSubsystem::SetPlayerLine(int32 ForChapter, const FString& Line)
{
	PlayerLines.Add(ForChapter, Line);
}

FString UAshesProgressSubsystem::GetPlayerLine(int32 ForChapter) const
{
	const FString* Found = PlayerLines.Find(ForChapter);
	return Found ? *Found : FString();
}

UAshesSaveGame* UAshesProgressSubsystem::MakeSave() const
{
	UAshesSaveGame* Save = NewObject<UAshesSaveGame>();
	Save->Chapter = Chapter;
	Save->Brains = Brains;
	Save->FoundClues = FoundClues;
	Save->Memories = Memories;
	Save->PlayerLines = PlayerLines;
	Save->Chapter2HidingPlace = Chapter2HidingPlace;
	Save->SavedAt = FDateTime::Now();
	return Save;
}

void UAshesProgressSubsystem::ApplySave(const UAshesSaveGame& Save)
{
	Chapter = FMath::Clamp(Save.Chapter, 1, 7);
	bSessionStarted = true;
	Brains = Save.Brains;
	FoundClues = Save.FoundClues;
	Memories = Save.Memories;
	PlayerLines = Save.PlayerLines;
	Chapter2HidingPlace = Save.Chapter2HidingPlace;

	// Brains already alive in the level take the loaded state now
	for (const TWeakObjectPtr<UNPCBrainComponent>& Weak : Tracked)
	{
		if (UNPCBrainComponent* Brain = Weak.Get())
		{
			if (const FAshesBrainState* State = Brains.Find(Brain->GetCharacterRow()))
			{
				Brain->ImportState(*State);
			}
		}
	}
	OnProgressLoaded.Broadcast();
}

bool UAshesProgressSubsystem::SaveCheckpoint()
{
	UAshesSaveGame* Save = MakeSave();
	const bool bOk = UGameplayStatics::SaveGameToSlot(Save, UAshesSaveGame::SlotName, UAshesSaveGame::UserIndex);
	UE_LOG(LogAshes, Log, TEXT("Checkpoint save %s (chapter %d)"), bOk ? TEXT("ok") : TEXT("FAILED"), Chapter);
	return bOk;
}

bool UAshesProgressSubsystem::LoadCheckpoint()
{
	if (!HasCheckpoint())
	{
		UE_LOG(LogAshes, Log, TEXT("Checkpoint load: no save slot"));
		return false;
	}
	const UAshesSaveGame* Save = Cast<UAshesSaveGame>(UGameplayStatics::LoadGameFromSlot(UAshesSaveGame::SlotName, UAshesSaveGame::UserIndex));
	if (!Save)
	{
		UE_LOG(LogAshes, Warning, TEXT("Checkpoint load: slot could not be read"));
		return false;
	}
	ApplySave(*Save);
	UE_LOG(LogAshes, Log, TEXT("Checkpoint loaded (chapter %d)"), Chapter);
	return true;
}

bool UAshesProgressSubsystem::HasCheckpoint()
{
	return UGameplayStatics::DoesSaveGameExist(UAshesSaveGame::SlotName, UAshesSaveGame::UserIndex);
}
