// AI-assisted: Claude Code, 14.11.2026, pure chapter flow state machine (card, day, night, key scene, ending). Reviewed by <pending>.

#include "ChapterFlow.h"

void FChapterFlow::StartChapter(int32 InChapter, const FChapterRow& InRow)
{
	Chapter = FMath::Clamp(InChapter, FirstChapter, LastChapter);
	Row = InRow;
	Phase = EChapterPhase::ChapterCard;
	bNightfallByChoice = false;
	bEndingFinished = false;
	ResolvedKeyScenes.Empty();
}

void FChapterFlow::FinishChapterCard()
{
	if (Phase != EChapterPhase::ChapterCard)
	{
		return;
	}
	Phase = (Chapter == SpiritWalkChapter) ? EChapterPhase::SpiritWalk : EChapterPhase::Day;
}

bool FChapterFlow::CanNightfall(int32 CluesFound) const
{
	return Phase == EChapterPhase::Day && CluesFound >= Row.RequiredClues;
}

bool FChapterFlow::Nightfall(int32 CluesFound, bool bPlayerChoice)
{
	if (Phase != EChapterPhase::Day || !(CanNightfall(CluesFound) || bPlayerChoice))
	{
		return false;
	}
	Phase = EChapterPhase::Night;
	bNightfallByChoice = bPlayerChoice;
	return true;
}

void FChapterFlow::FinishDance()
{
	if (Phase != EChapterPhase::Night)
	{
		return;
	}
	Phase = GetKeyScenes().IsEmpty() ? EChapterPhase::Ending : EChapterPhase::KeyScene;
}

bool FChapterFlow::ResolveKeyScene(FName SceneRow)
{
	if (Phase != EChapterPhase::KeyScene)
	{
		return false;
	}
	const TArray<FName> Scenes = GetKeyScenes();
	if (!Scenes.Contains(SceneRow) || ResolvedKeyScenes.Contains(SceneRow))
	{
		return false;
	}
	ResolvedKeyScenes.Add(SceneRow);
	bool bAll = true;
	for (const FName& Scene : Scenes)
	{
		if (!ResolvedKeyScenes.Contains(Scene))
		{
			bAll = false;
			break;
		}
	}
	if (bAll)
	{
		Phase = EChapterPhase::Ending;
	}
	return true;
}

void FChapterFlow::FinishSpiritWalk()
{
	if (Phase == EChapterPhase::SpiritWalk)
	{
		Phase = EChapterPhase::Ending;
	}
}

void FChapterFlow::FinishEnding()
{
	if (Phase != EChapterPhase::Ending)
	{
		return;
	}
	if (Chapter >= LastChapter)
	{
		Phase = EChapterPhase::Finished;
	}
	else
	{
		bEndingFinished = true;
	}
}

bool FChapterFlow::CanBeCaught() const
{
	const bool bPhaseOk = Phase == EChapterPhase::Day || Phase == EChapterPhase::Night || Phase == EChapterPhase::KeyScene;
	return Row.bCanBeCaught && bPhaseOk; // the data decides (DT_Chapters bCanBeCaught: false in Chapters 6-7)
}

bool FChapterFlow::IsNight() const
{
	return Phase == EChapterPhase::Night || Phase == EChapterPhase::KeyScene || Phase == EChapterPhase::Ending;
}

TArray<FName> FChapterFlow::GetKeyScenes() const
{
	TArray<FString> Parts;
	Row.KeyScenes.ParseIntoArray(Parts, TEXT(";"), true);
	TArray<FName> Result;
	for (FString& Part : Parts)
	{
		Part.TrimStartAndEndInline();
		if (!Part.IsEmpty())
		{
			Result.Add(FName(*Part));
		}
	}
	return Result;
}

FString FChapterFlow::GetGoalLine() const
{
	switch (Phase)
	{
	case EChapterPhase::ChapterCard:
	case EChapterPhase::Day:
	case EChapterPhase::KeyScene:
		return Row.Question;
	case EChapterPhase::Night:
		return Row.NightGoal.IsEmpty() ? FString(TEXT("Perform in the Throne Hall")) : Row.NightGoal;
	case EChapterPhase::SpiritWalk:
		return TEXT("Find the embers");
	default:
		return FString();
	}
}

FName FChapterFlow::MakeSpawnTag(int32 InChapter, bool bNight)
{
	return FName(*FString::Printf(TEXT("Ch%d.%s"), InChapter, bNight ? TEXT("Night") : TEXT("Day")));
}

FName FChapterFlow::MakeChapterTag(int32 InChapter)
{
	return FName(*FString::Printf(TEXT("Ch%d"), InChapter));
}

bool FChapterFlow::IsTagVisible(const TArray<FName>& ActorTags) const
{
	const FName Day(TEXT("Day"));
	const FName Night(TEXT("Night"));
	bool bHasChapterTag = false;
	bool bChapterMatch = false;
	for (const FName& Tag : ActorTags)
	{
		if (Tag == Day)
		{
			if (IsNight())
			{
				return false;
			}
			continue;
		}
		if (Tag == Night)
		{
			if (!IsNight())
			{
				return false;
			}
			continue;
		}
		const FString Name = Tag.ToString();
		if (Name.Len() > 2 && Name.StartsWith(TEXT("Ch"), ESearchCase::IgnoreCase) && Name.Mid(2).IsNumeric()
			&& !Name.Mid(2).Contains(TEXT("."))  && !Name.Mid(2).Contains(TEXT("-")) && !Name.Mid(2).Contains(TEXT("+")))
		{
			bHasChapterTag = true;
			if (Tag == MakeChapterTag(Chapter))
			{
				bChapterMatch = true;
			}
		}
	}
	return !bHasChapterTag || bChapterMatch;
}
