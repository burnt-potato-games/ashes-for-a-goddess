// AI-assisted: Claude Code, 14.11.2026, Automation tests for FChapterFlow (Phase 8). Reviewed by <pending>.

#include "CoreMinimal.h"
#include "Misc/AutomationTest.h"
#include "ChapterFlow.h"

#if WITH_DEV_AUTOMATION_TESTS

namespace ChapterFlowTestData
{
	FChapterRow MakeRow(int32 Chapter)
	{
		FChapterRow Row;
		Row.Chapter = Chapter;
		switch (Chapter)
		{
		case 1:
			Row.RequiredClues = 3;
			Row.KeyScenes = TEXT("Ch1_ZafirKeyScene");
			Row.Question = TEXT("Why does the other dancer carry a blade?");
			break;
		case 3:
			Row.RequiredClues = 3;
			Row.KeyScenes = TEXT("Ch3_VashirAudience;Ch3_ZafirFountain");
			Row.NightGoal = TEXT("Dance for the king");
			Row.Question = TEXT("Who whispers in the court?");
			break;
		case 6:
			Row.RequiredClues = 0;
			Row.bCanBeCaught = false;
			Row.KeyScenes = TEXT("Ch6_Scene");
			break;
		default:
			Row.RequiredClues = 0;
			Row.KeyScenes = TEXT("");
			break;
		}
		return Row;
	}

	FChapterFlow Start(int32 Chapter)
	{
		FChapterFlow Flow;
		Flow.StartChapter(Chapter, MakeRow(Chapter));
		return Flow;
	}
}

IMPLEMENT_SIMPLE_AUTOMATION_TEST(FChapterFlowFullChapterTest, "Ashes.ChapterFlow.FullChapter",
	EAutomationTestFlags::EditorContext | EAutomationTestFlags::ClientContext | EAutomationTestFlags::ProductFilter)
bool FChapterFlowFullChapterTest::RunTest(const FString& Parameters)
{
	FChapterFlow Flow = ChapterFlowTestData::Start(1);
	TestEqual(TEXT("card phase"), Flow.GetPhase(), EChapterPhase::ChapterCard);
	TestEqual(TEXT("card goal"), Flow.GetGoalLine(), FString(TEXT("Why does the other dancer carry a blade?")));
	Flow.FinishChapterCard();
	TestEqual(TEXT("day phase"), Flow.GetPhase(), EChapterPhase::Day);
	TestFalse(TEXT("day is not night"), Flow.IsNight());
	TestFalse(TEXT("2 clues refused"), Flow.Nightfall(2, false));
	TestEqual(TEXT("still day"), Flow.GetPhase(), EChapterPhase::Day);
	TestTrue(TEXT("3 clues allowed"), Flow.Nightfall(3, false));
	TestEqual(TEXT("night phase"), Flow.GetPhase(), EChapterPhase::Night);
	TestFalse(TEXT("not by choice"), Flow.WasNightfallByChoice());
	TestEqual(TEXT("night goal default"), Flow.GetGoalLine(), FString(TEXT("Perform in the Throne Hall")));
	Flow.FinishDance();
	TestEqual(TEXT("key scene phase"), Flow.GetPhase(), EChapterPhase::KeyScene);
	TestEqual(TEXT("key scene goal"), Flow.GetGoalLine(), FString(TEXT("Why does the other dancer carry a blade?")));
	TestFalse(TEXT("wrong scene ignored"), Flow.ResolveKeyScene(FName(TEXT("Other"))));
	TestEqual(TEXT("still key scene"), Flow.GetPhase(), EChapterPhase::KeyScene);
	TestTrue(TEXT("right scene counts"), Flow.ResolveKeyScene(FName(TEXT("Ch1_ZafirKeyScene"))));
	TestEqual(TEXT("ending phase"), Flow.GetPhase(), EChapterPhase::Ending);
	TestTrue(TEXT("ending is night"), Flow.IsNight());
	TestEqual(TEXT("ending goal empty"), Flow.GetGoalLine(), FString());
	TestFalse(TEXT("not ready yet"), Flow.IsReadyForNextChapter());
	Flow.FinishEnding();
	TestTrue(TEXT("ready for next"), Flow.IsReadyForNextChapter());
	return true;
}

IMPLEMENT_SIMPLE_AUTOMATION_TEST(FChapterFlowNightfallByChoiceTest, "Ashes.ChapterFlow.NightfallByChoice",
	EAutomationTestFlags::EditorContext | EAutomationTestFlags::ClientContext | EAutomationTestFlags::ProductFilter)
bool FChapterFlowNightfallByChoiceTest::RunTest(const FString& Parameters)
{
	FChapterFlow Flow = ChapterFlowTestData::Start(1);
	Flow.FinishChapterCard();
	TestFalse(TEXT("cannot nightfall by itself"), Flow.CanNightfall(0));
	TestTrue(TEXT("choice starts night"), Flow.Nightfall(0, true));
	TestTrue(TEXT("choice remembered"), Flow.WasNightfallByChoice());
	TestEqual(TEXT("night"), Flow.GetPhase(), EChapterPhase::Night);

	FChapterFlow Six = ChapterFlowTestData::Start(6);
	Six.FinishChapterCard();
	TestTrue(TEXT("ch6 can nightfall with 0 clues"), Six.CanNightfall(0));
	TestTrue(TEXT("ch6 nightfall without choice"), Six.Nightfall(0, false));
	TestFalse(TEXT("not by choice"), Six.WasNightfallByChoice());
	return true;
}

IMPLEMENT_SIMPLE_AUTOMATION_TEST(FChapterFlowTwoKeyScenesTest, "Ashes.ChapterFlow.TwoKeyScenes",
	EAutomationTestFlags::EditorContext | EAutomationTestFlags::ClientContext | EAutomationTestFlags::ProductFilter)
bool FChapterFlowTwoKeyScenesTest::RunTest(const FString& Parameters)
{
	FChapterFlow Flow = ChapterFlowTestData::Start(3);
	TestEqual(TEXT("two key scenes"), Flow.GetKeyScenes().Num(), 2);
	Flow.FinishChapterCard();
	TestTrue(TEXT("nightfall"), Flow.Nightfall(3, false));
	TestEqual(TEXT("night goal"), Flow.GetGoalLine(), FString(TEXT("Dance for the king")));
	Flow.FinishDance();
	TestEqual(TEXT("key scene"), Flow.GetPhase(), EChapterPhase::KeyScene);
	TestTrue(TEXT("first counts"), Flow.ResolveKeyScene(FName(TEXT("Ch3_VashirAudience"))));
	TestEqual(TEXT("still key scene"), Flow.GetPhase(), EChapterPhase::KeyScene);
	TestFalse(TEXT("repeat does not count"), Flow.ResolveKeyScene(FName(TEXT("Ch3_VashirAudience"))));
	TestEqual(TEXT("still key scene after repeat"), Flow.GetPhase(), EChapterPhase::KeyScene);
	TestEqual(TEXT("one resolved"), Flow.GetResolvedKeyScenes().Num(), 1);
	TestTrue(TEXT("second counts"), Flow.ResolveKeyScene(FName(TEXT("Ch3_ZafirFountain"))));
	TestEqual(TEXT("ending"), Flow.GetPhase(), EChapterPhase::Ending);
	return true;
}

IMPLEMENT_SIMPLE_AUTOMATION_TEST(FChapterFlowSpiritWalkAndCaughtTest, "Ashes.ChapterFlow.SpiritWalkAndCaught",
	EAutomationTestFlags::EditorContext | EAutomationTestFlags::ClientContext | EAutomationTestFlags::ProductFilter)
bool FChapterFlowSpiritWalkAndCaughtTest::RunTest(const FString& Parameters)
{
	FChapterFlow Seven = ChapterFlowTestData::Start(7);
	TestEqual(TEXT("card"), Seven.GetPhase(), EChapterPhase::ChapterCard);
	Seven.FinishChapterCard();
	TestEqual(TEXT("spirit walk"), Seven.GetPhase(), EChapterPhase::SpiritWalk);
	TestEqual(TEXT("spirit goal"), Seven.GetGoalLine(), FString(TEXT("Find the embers")));
	TestFalse(TEXT("spirit walk is not night"), Seven.IsNight());
	TestFalse(TEXT("cannot be caught in ch7"), Seven.CanBeCaught());
	Seven.FinishSpiritWalk();
	TestEqual(TEXT("ending"), Seven.GetPhase(), EChapterPhase::Ending);
	Seven.FinishEnding();
	TestEqual(TEXT("finished"), Seven.GetPhase(), EChapterPhase::Finished);
	TestFalse(TEXT("not ready for next"), Seven.IsReadyForNextChapter());

	FChapterFlow One = ChapterFlowTestData::Start(1);
	TestFalse(TEXT("not caught on the card"), One.CanBeCaught());
	One.FinishChapterCard();
	TestTrue(TEXT("caught in day"), One.CanBeCaught());
	One.Nightfall(0, true);
	TestTrue(TEXT("caught at night"), One.CanBeCaught());
	One.FinishDance();
	TestEqual(TEXT("key scene"), One.GetPhase(), EChapterPhase::KeyScene);
	TestTrue(TEXT("caught in key scene"), One.CanBeCaught());

	FChapterFlow Six = ChapterFlowTestData::Start(6);
	Six.FinishChapterCard();
	TestFalse(TEXT("cannot be caught in ch6"), Six.CanBeCaught());
	return true;
}

IMPLEMENT_SIMPLE_AUTOMATION_TEST(FChapterFlowTagsTest, "Ashes.ChapterFlow.Tags",
	EAutomationTestFlags::EditorContext | EAutomationTestFlags::ClientContext | EAutomationTestFlags::ProductFilter)
bool FChapterFlowTagsTest::RunTest(const FString& Parameters)
{
	TestEqual(TEXT("spawn day"), FChapterFlow::MakeSpawnTag(1, false), FName(TEXT("Ch1.Day")));
	TestEqual(TEXT("spawn night"), FChapterFlow::MakeSpawnTag(1, true), FName(TEXT("Ch1.Night")));
	TestEqual(TEXT("chapter tag"), FChapterFlow::MakeChapterTag(1), FName(TEXT("Ch1")));

	FChapterFlow Five = ChapterFlowTestData::Start(5);
	Five.FinishChapterCard();
	FChapterFlow Three = ChapterFlowTestData::Start(3);
	Three.FinishChapterCard();
	TestTrue(TEXT("untagged visible"), Three.IsTagVisible({}));
	const TArray<FName> Ch45 = { FName(TEXT("Ch4")), FName(TEXT("Ch5")) };
	TestTrue(TEXT("Ch4/Ch5 visible in 5"), Five.IsTagVisible(Ch45));
	TestFalse(TEXT("Ch4/Ch5 hidden in 3"), Three.IsTagVisible(Ch45));

	FChapterFlow One = ChapterFlowTestData::Start(1);
	One.FinishChapterCard();
	const TArray<FName> NightTag = { FName(TEXT("Night")) };
	const TArray<FName> Ch1Day = { FName(TEXT("Ch1")), FName(TEXT("Day")) };
	TestFalse(TEXT("Night hidden in day"), One.IsTagVisible(NightTag));
	TestTrue(TEXT("Ch1+Day visible in ch1 day"), One.IsTagVisible(Ch1Day));
	TestFalse(TEXT("Ch1+Day hidden in ch3 day? no: ch3 mismatch"), Three.IsTagVisible(Ch1Day));
	const TArray<FName> SpawnTag = { FName(TEXT("Ch1.Day")) };
	TestTrue(TEXT("spawn tag is not a chapter tag"), Three.IsTagVisible(SpawnTag));

	One.Nightfall(0, true);
	TestFalse(TEXT("Ch1+Day hidden at night"), One.IsTagVisible(Ch1Day));
	One.FinishDance();
	TestEqual(TEXT("key scene"), One.GetPhase(), EChapterPhase::KeyScene);
	TestTrue(TEXT("Night visible in key scene"), One.IsTagVisible(NightTag));
	return true;
}

#endif // WITH_DEV_AUTOMATION_TESTS
