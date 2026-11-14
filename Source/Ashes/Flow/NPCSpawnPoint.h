// AI-assisted: Claude Code, 14.11.2026, where a character stands in a chapter and phase (BP_NPCSpawnPoint base, Phase 8). Reviewed by <pending>.

#pragma once

#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "NPCSpawnPoint.generated.h"

class UArrowComponent;

/**
 *  Base of BP_NPCSpawnPoint (level-design.md). Merve places one per character, chapter and phase and gives it the
 *  actor tag "Ch<N>.Day" or "Ch<N>.Night" (e.g. Ch1.Night). UDayNightSubsystem moves the AAshesNPC whose
 *  CharacterRowName matches here when that chapter and phase start, and hides a character that has spawn points in
 *  the level but none for the current chapter and phase. Invisible in the game.
 */
UCLASS(Blueprintable)
class ASHES_API ANPCSpawnPoint : public AActor
{
	GENERATED_BODY()

public:

	ANPCSpawnPoint();

	/** DT_Characters row of the character who stands here (the AAshesNPC's CharacterRowName) */
	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category="Spawn")
	FName CharacterRow;

	/** Optional: DT_Scenes row the character opens with E while standing here (e.g. the chapter's key scene); empty = keep the NPC's own */
	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category="Spawn")
	FName SceneRow;

protected:

	/** Facing of the character (editor only) */
	UPROPERTY(VisibleAnywhere, Category="Spawn")
	TObjectPtr<UArrowComponent> Arrow;
};
