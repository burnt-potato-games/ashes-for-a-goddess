// AI-assisted: Claude Code, 14.11.2026, runs the chapter flow in the world: chapter card, day, night, key scene, ending, checkpoint, caught (Phase 8). Reviewed by <pending>.

#pragma once

#include "CoreMinimal.h"
#include "Subsystems/WorldSubsystem.h"
#include "ChapterFlow.h"
#include "DayNightSubsystem.generated.h"

class UAshesProgressSubsystem;

DECLARE_DYNAMIC_MULTICAST_DELEGATE_ThreeParams(FAshesChapterCard, int32, Chapter, const FString&, Title, const FString&, Verse);
DECLARE_DYNAMIC_MULTICAST_DELEGATE_OneParam(FAshesChapterPhaseChanged, EChapterPhase, Phase);
DECLARE_DYNAMIC_MULTICAST_DELEGATE_OneParam(FAshesGoalChanged, const FString&, GoalLine);
DECLARE_DYNAMIC_MULTICAST_DELEGATE(FAshesNightfall);

/**
 *  The chapter flow of technical_design.md 4.5b in the level (rules in FChapterFlow, progress in UAshesProgressSubsystem):
 *  chapter card (3 s) -> Day -> nightfall (clues found, or "Go to perform") -> Night (dance) -> KeyScene (the chapter's
 *  key scene in the Scene Director) -> in-engine ending (3 s after the conversation closes) -> next chapter.
 *  At every chapter start the checkpoint is saved. Caught (Chapters 1-5) loads the checkpoint and reloads the level.
 *
 *  In the world it shows or hides actors by tag (see FChapterFlow::IsTagVisible: "Ch<N>", "Day", "Night"; a Post
 *  Process Volume is enabled / disabled instead) and moves each AAshesNPC to its ANPCSpawnPoint for the chapter and
 *  phase ("Ch<N>.Day" / "Ch<N>.Night"). It starts by itself in a level with at least one ANPCSpawnPoint or
 *  AAshesFlowTrigger; elsewhere (L_Test) with the console: Ashes.Flow.Start [chapter].
 */
UCLASS()
class ASHES_API UDayNightSubsystem : public UWorldSubsystem
{
	GENERATED_BODY()

public:

	virtual void OnWorldBeginPlay(UWorld& InWorld) override;
	virtual void Deinitialize() override;

	/** Starts a chapter at its card; saves the checkpoint unless bSaveCheckpoint is false (the chapter was just loaded from it) */
	UFUNCTION(BlueprintCallable, Category="Ashes|Flow")
	void StartChapter(int32 Chapter, bool bSaveCheckpoint = true);

	/** Night falls if the chapter's clues are found, or always when the player chose "Go to perform" */
	UFUNCTION(BlueprintCallable, Category="Ashes|Flow")
	bool RequestNightfall(bool bPlayerChoice);

	/** The night's dance is over (the dance minigame calls this in Phase 11) */
	UFUNCTION(BlueprintCallable, Category="Ashes|Flow")
	void FinishDance();

	/** Chapter 7: all embers found (the spirit walk calls this in Phase 14) */
	UFUNCTION(BlueprintCallable, Category="Ashes|Flow")
	void FinishSpiritWalk();

	/** Suspicion reached 100: restart the chapter from its checkpoint (only where the chapter can be lost) */
	UFUNCTION(BlueprintCallable, Category="Ashes|Flow")
	void Caught();

	/** Menu actions (Phase 15 wires the buttons): a new game, or the last checkpoint; both reload the current level */
	UFUNCTION(BlueprintCallable, Category="Ashes|Flow")
	void NewGame();

	UFUNCTION(BlueprintCallable, Category="Ashes|Flow")
	bool Continue();

	UFUNCTION(BlueprintPure, Category="Ashes|Flow")
	EChapterPhase GetPhase() const { return Flow.GetPhase(); }

	UFUNCTION(BlueprintPure, Category="Ashes|Flow")
	int32 GetChapter() const { return Flow.GetChapter(); }

	UFUNCTION(BlueprintPure, Category="Ashes|Flow")
	FString GetGoalLine() const { return Flow.GetGoalLine(); }

	UFUNCTION(BlueprintPure, Category="Ashes|Flow")
	bool IsNight() const { return Flow.IsNight(); }

	const FChapterFlow& GetFlow() const { return Flow; }

	/** One log line: chapter, phase, goal, clues, key scenes (debug: Ashes.Flow.Status) */
	FString GetStatusText() const;

	/** Chapter card for the UI (WBP_ChapterCard, Phase 15) */
	UPROPERTY(BlueprintAssignable, Category="Ashes|Flow")
	FAshesChapterCard OnChapterCard;

	UPROPERTY(BlueprintAssignable, Category="Ashes|Flow")
	FAshesChapterPhaseChanged OnPhaseChanged;

	/** The HUD goal line changed */
	UPROPERTY(BlueprintAssignable, Category="Ashes|Flow")
	FAshesGoalChanged OnGoalChanged;

	/** The bell: night falls (sound and lighting cue for Tala / Merve) */
	UPROPERTY(BlueprintAssignable, Category="Ashes|Flow")
	FAshesNightfall OnNightfall;

	/** How long the chapter card and the in-engine ending stay before the flow moves on */
	static constexpr float ChapterCardSeconds = 3.f;
	static constexpr float EndingSeconds = 3.f;

private:

	FChapterFlow Flow;

	/** Shows / hides tagged actors and places the NPCs for the current chapter and phase */
	void ApplyToWorld();

	/** After every phase change: world, delegates, log */
	void PhaseChanged();

	UAshesProgressSubsystem* GetProgress() const;

	/** Scene Director events */
	UFUNCTION()
	void HandleSceneResolved(bool bFull);
	UFUNCTION()
	void HandleSceneEnded();
	UFUNCTION()
	void HandleCaught();

	/** The key scene was resolved; the in-engine ending starts when the conversation screen closes */
	bool bEndingPending = false;

	/** Caught during a conversation: the checkpoint is loaded when the player leaves it */
	bool bCaughtPending = false;

	/** A new clue may open the night (UAshesProgressSubsystem::OnClueAdded) */
	FDelegateHandle ClueAddedHandle;

	/** Reloads the current level (after Caught, New Game or Continue) */
	void ReloadLevel();

	FTimerHandle CardTimer;
	FTimerHandle EndingTimer;
};
