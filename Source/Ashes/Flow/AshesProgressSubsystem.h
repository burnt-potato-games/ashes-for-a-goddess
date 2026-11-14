// AI-assisted: Claude Code, 14.11.2026, game progress that survives level loads and the checkpoint save (Phase 8); session flag and clue event (14.11.2026). Reviewed by <pending>.
#pragma once

#include "CoreMinimal.h"
#include "Subsystems/GameInstanceSubsystem.h"
#include "NPCBrainComponent.h"
#include "AshesProgressSubsystem.generated.h"

class UAshesSaveGame;

DECLARE_MULTICAST_DELEGATE(FOnProgressLoaded);

/** Lives as long as the game instance: chapter, brains, clues, memories and player lines across level loads */
UCLASS()
class ASHES_API UAshesProgressSubsystem : public UGameInstanceSubsystem
{
	GENERATED_BODY()

public:
	/** Reset to chapter 1 with nothing found */
	UFUNCTION(BlueprintCallable, Category="Ashes|Progress")
	void NewGame();

	UFUNCTION(BlueprintPure, Category="Ashes|Progress")
	int32 GetChapter() const { return Chapter; }

	/** Clamped to 1..7 */
	UFUNCTION(BlueprintCallable, Category="Ashes|Progress")
	void SetChapter(int32 NewChapter);

	void StoreBrain(FName CharacterRow, const FAshesBrainState& State);
	bool GetBrain(FName CharacterRow, FAshesBrainState& Out) const;

	/** Call after InitFromCard: imports the stored state, then stores on every change of the brain */
	void TrackBrain(UNPCBrainComponent* Brain);

	/** False if the clue was already found */
	UFUNCTION(BlueprintCallable, Category="Ashes|Progress")
	bool AddClue(FName Clue);

	const TArray<FName>& GetFoundClues() const { return FoundClues; }

	UFUNCTION(BlueprintPure, Category="Ashes|Progress")
	int32 GetClueCount() const { return FoundClues.Num(); }

	UFUNCTION(BlueprintCallable, Category="Ashes|Progress")
	void SetPlayerLine(int32 ForChapter, const FString& Line);

	UFUNCTION(BlueprintPure, Category="Ashes|Progress")
	FString GetPlayerLine(int32 ForChapter) const;

	UFUNCTION(BlueprintCallable, Category="Ashes|Progress")
	UAshesSaveGame* MakeSave() const;

	void ApplySave(const UAshesSaveGame& Save);

	UFUNCTION(BlueprintCallable, Category="Ashes|Progress")
	bool SaveCheckpoint();

	UFUNCTION(BlueprintCallable, Category="Ashes|Progress")
	bool LoadCheckpoint();

	UFUNCTION(BlueprintPure, Category="Ashes|Progress")
	static bool HasCheckpoint();

	/** True once this game instance has a real progress: after NewGame or a loaded checkpoint (a fresh instance has neither) */
	UFUNCTION(BlueprintPure, Category="Ashes|Progress")
	bool IsSessionStarted() const { return bSessionStarted; }

	/** Fires after ApplySave and NewGame */
	FOnProgressLoaded OnProgressLoaded;

	/** Fires after a new clue was added (the chapter flow checks nightfall) */
	DECLARE_MULTICAST_DELEGATE_OneParam(FOnClueAdded, FName);
	FOnClueAdded OnClueAdded;

	TArray<FString> Memories;
	FName Chapter2HidingPlace;

private:
	int32 Chapter = 1;
	bool bSessionStarted = false;
	TMap<FName, FAshesBrainState> Brains;
	TArray<FName> FoundClues;
	TMap<int32, FString> PlayerLines;
	TSet<TWeakObjectPtr<UNPCBrainComponent>> Tracked;
};
