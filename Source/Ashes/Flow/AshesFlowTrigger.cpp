// AI-assisted: Claude Code, 14.11.2026, placeholder trigger volume that moves the chapter flow on (Phase 8). Reviewed by <pending>.

#include "AshesFlowTrigger.h"
#include "DayNightSubsystem.h"
#include "Components/BoxComponent.h"
#include "GameFramework/Pawn.h"
#include "Engine/World.h"

AAshesFlowTrigger::AAshesFlowTrigger()
{
	PrimaryActorTick.bCanEverTick = false;
	Box = CreateDefaultSubobject<UBoxComponent>(TEXT("Box"));
	Box->SetBoxExtent(FVector(150.f, 150.f, 100.f));
	Box->SetCollisionProfileName(TEXT("Trigger"));
	SetRootComponent(Box);
	Box->OnComponentBeginOverlap.AddDynamic(this, &AAshesFlowTrigger::HandleOverlap);
}

void AAshesFlowTrigger::HandleOverlap(UPrimitiveComponent* OverlappedComponent, AActor* OtherActor, UPrimitiveComponent* OtherComp,
	int32 OtherBodyIndex, bool bFromSweep, const FHitResult& SweepResult)
{
	const APawn* Pawn = Cast<APawn>(OtherActor);
	UDayNightSubsystem* Flow = GetWorld() ? GetWorld()->GetSubsystem<UDayNightSubsystem>() : nullptr;
	if (!Pawn || !Pawn->IsPlayerControlled() || !Flow)
	{
		return;
	}
	switch (Action)
	{
	case EAshesFlowTriggerAction::GoToPerform:      Flow->RequestNightfall(true); break;
	case EAshesFlowTriggerAction::NightfallIfReady: Flow->RequestNightfall(false); break;
	case EAshesFlowTriggerAction::FinishDance:      Flow->FinishDance(); break;
	case EAshesFlowTriggerAction::FinishSpiritWalk: Flow->FinishSpiritWalk(); break;
	}
}
