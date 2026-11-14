// AI-assisted: Claude Code, 14.11.2026, checkpoint save game data (Phase 8). Reviewed by <pending>.
#pragma once

#include "CoreMinimal.h"
#include "GameFramework/SaveGame.h"
#include "NPCBrainComponent.h"
#include "AshesSaveGame.generated.h"

/** The checkpoint save (technical_design.md section 8): progress only, never a secret or a prompt */
UCLASS()
class ASHES_API UAshesSaveGame : public USaveGame
{
	GENERATED_BODY()

public:
	static const FString SlotName;
	static constexpr int32 UserIndex = 0;

	UPROPERTY(SaveGame)
	int32 SaveVersion = 1;

	UPROPERTY(SaveGame)
	int32 Chapter = 1;

	/** Brain state per character row */
	UPROPERTY(SaveGame)
	TMap<FName, FAshesBrainState> Brains;

	UPROPERTY(SaveGame)
	TArray<FName> FoundClues;

	UPROPERTY(SaveGame)
	TArray<FString> Memories;

	/** The player's chosen line per chapter */
	UPROPERTY(SaveGame)
	TMap<int32, FString> PlayerLines;

	UPROPERTY(SaveGame)
	FName Chapter2HidingPlace;

	UPROPERTY(SaveGame)
	FDateTime SavedAt;
};
