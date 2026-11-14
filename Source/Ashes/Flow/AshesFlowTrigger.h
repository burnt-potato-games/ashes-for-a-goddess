// AI-assisted: Claude Code, 14.11.2026, placeholder trigger volume that moves the chapter flow on (Phase 8). Reviewed by <pending>.

#pragma once

#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "AshesFlowTrigger.generated.h"

class UBoxComponent;

/** What walking into the trigger does */
UENUM(BlueprintType)
enum class EAshesFlowTriggerAction : uint8
{
	/** "Go to perform": night falls even without the clues (the player's choice) */
	GoToPerform,
	/** Night falls only if the chapter's clues are found */
	NightfallIfReady,
	/** Placeholder until the dance minigame (Phase 11): the dance counts as done */
	FinishDance,
	/** Chapter 7 placeholder until the spirit walk (Phase 14) */
	FinishSpiritWalk
};

/**
 *  Placeholder for testing the chapter flow in a level: when Sahra walks in, UDayNightSubsystem does the action.
 *  Merve or Baha place it where the real system will later be (e.g. the Throne Hall door for GoToPerform).
 */
UCLASS(Blueprintable)
class ASHES_API AAshesFlowTrigger : public AActor
{
	GENERATED_BODY()

public:

	AAshesFlowTrigger();

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category="Flow")
	EAshesFlowTriggerAction Action = EAshesFlowTriggerAction::GoToPerform;

protected:

	UPROPERTY(VisibleAnywhere, Category="Flow")
	TObjectPtr<UBoxComponent> Box;

	UFUNCTION()
	void HandleOverlap(UPrimitiveComponent* OverlappedComponent, AActor* OtherActor, UPrimitiveComponent* OtherComp, int32 OtherBodyIndex, bool bFromSweep, const FHitResult& SweepResult);
};
