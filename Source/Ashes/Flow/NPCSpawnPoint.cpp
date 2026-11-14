// AI-assisted: Claude Code, 14.11.2026, where a character stands in a chapter and phase (BP_NPCSpawnPoint base, Phase 8). Reviewed by <pending>.

#include "NPCSpawnPoint.h"
#include "Components/ArrowComponent.h"

ANPCSpawnPoint::ANPCSpawnPoint()
{
	PrimaryActorTick.bCanEverTick = false;
	SetRootComponent(CreateDefaultSubobject<USceneComponent>(TEXT("Root")));
	Arrow = CreateDefaultSubobject<UArrowComponent>(TEXT("Arrow"));
	Arrow->SetupAttachment(GetRootComponent());
	Arrow->SetHiddenInGame(true);
	Arrow->bIsEditorOnly = true;
	SetActorHiddenInGame(true);
	SetCanBeDamaged(false);
}
