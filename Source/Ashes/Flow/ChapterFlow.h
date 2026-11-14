// AI-assisted: Claude Code, 14.11.2026, pure chapter flow state machine (card, day, night, key scene, ending). Reviewed by <pending>.
#pragma once

#include "CoreMinimal.h"
#include "AshesTypes.h"

/** Pure chapter state: knows nothing about the world, UI or the LLM. */
struct ASHES_API FChapterFlow
{
	static constexpr int32 FirstChapter = 1;
	static constexpr int32 LastChapter = 7;
	static constexpr int32 SpiritWalkChapter = 7;

	/** Keeps the row, clamps the chapter to 1..7, resets; phase = ChapterCard */
	void StartChapter(int32 Chapter, const FChapterRow& Row);

	/** ChapterCard -> Day (chapter 7 -> SpiritWalk) */
	void FinishChapterCard();

	/** True only in Day with enough clues */
	bool CanNightfall(int32 CluesFound) const;

	/** Day -> Night when the clues are enough or the player chooses it; returns whether it changed */
	bool Nightfall(int32 CluesFound, bool bPlayerChoice);

	/** Night -> KeyScene (Ending if the row has no key scenes) */
	void FinishDance();

	/** KeyScene only: true if the scene counted; all resolved -> Ending */
	bool ResolveKeyScene(FName SceneRow);

	/** SpiritWalk -> Ending */
	void FinishSpiritWalk();

	/** Ending -> Finished in chapter 7; otherwise IsReadyForNextChapter() becomes true */
	void FinishEnding();

	bool IsReadyForNextChapter() const { return bEndingFinished && Phase == EChapterPhase::Ending && Chapter < LastChapter; }

	/** Chapters 6 and 7 cannot be lost */
	bool CanBeCaught() const;

	EChapterPhase GetPhase() const { return Phase; }
	int32 GetChapter() const { return Chapter; }
	const FChapterRow& GetRow() const { return Row; }
	bool WasNightfallByChoice() const { return bNightfallByChoice; }
	bool IsNight() const;
	TArray<FName> GetKeyScenes() const;
	const TSet<FName>& GetResolvedKeyScenes() const { return ResolvedKeyScenes; }

	FString GetGoalLine() const;

	/** "Ch1.Day" / "Ch1.Night" */
	static FName MakeSpawnTag(int32 Chapter, bool bNight);
	/** "Ch1" */
	static FName MakeChapterTag(int32 Chapter);

	/** Chapter dressing / light rule: Ch<N> tags and Day / Night tags must both pass */
	bool IsTagVisible(const TArray<FName>& ActorTags) const;

private:
	EChapterPhase Phase = EChapterPhase::None;
	int32 Chapter = 0;
	FChapterRow Row;
	bool bNightfallByChoice = false;
	bool bEndingFinished = false;
	TSet<FName> ResolvedKeyScenes;
};
