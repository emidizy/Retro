namespace Retro.Application.Retrospectives.Topics;

public static class IceBreakerTopics
{
    private const int MaxTopics = 1500;

    public static IReadOnlyList<string> All { get; } = BuildTopics();

    public static int Count => All.Count;

    public static int RandomIndex() => Random.Shared.Next(All.Count);

    public static int NextRandomIndex(int currentIndex)
    {
        if (All.Count <= 1)
        {
            return 0;
        }

        return (currentIndex + 1 + Random.Shared.Next(All.Count - 1)) % All.Count;
    }

    public static string Get(int index)
        => All[Math.Clamp(index, 0, All.Count - 1)];

    private static IReadOnlyList<string> BuildTopics()
    {
        var categories = new[]
        {
            CheckInTopics(),
            TeamTopics(),
            SprintTopics(),
            FunnyTopics(),
            GetToKnowYouTopics()
        };

        var topics = new List<string>(MaxTopics);
        var maxCategoryCount = categories.Max(category => category.Count);
        for (var index = 0; index < maxCategoryCount && topics.Count < MaxTopics; index++)
        {
            foreach (var category in categories)
            {
                if (index >= category.Count)
                {
                    continue;
                }

                topics.Add(category[index]);
                if (topics.Count == MaxTopics)
                {
                    break;
                }
            }
        }

        return topics;
    }

    private static List<string> Unique(IEnumerable<string> topics)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<string>();
        foreach (var topic in topics)
        {
            var normalized = topic.Trim();
            if (normalized.Length > 0 && seen.Add(normalized))
            {
                result.Add(normalized);
            }
        }

        return result;
    }

    private static List<string> CheckInTopics()
    {
        var topics = new List<string>();
        var times = new[] { "today", "this week", "this sprint", "this month", "this quarter" };
        var checkInStems = new[]
        {
            "What made you smile at work {time}?",
            "What drained your energy at work {time}?",
            "What are you most proud of from {time}?",
            "What surprised you at work {time}?",
            "What felt easier than expected {time}?",
            "What felt harder than expected {time}?",
            "What is one small win you had {time}?",
            "What is one thing you would do differently {time}?",
            "What has been taking up most of your headspace {time}?",
            "What are you looking forward to {time}?",
            "What is one thing you learned {time}?",
            "What is one thing you are grateful for {time}?",
            "What is one thing that helped you focus {time}?",
            "What is one thing that got in your way {time}?",
            "What is one question you wish someone would ask you {time}?",
            "What is one thing you are curious about {time}?",
            "What is one thing you are ready to leave behind {time}?",
            "What is one thing you want to protect in your calendar {time}?",
            "What is one thing you want to simplify {time}?",
            "What gave you energy {time}?"
        };
        foreach (var time in times)
        {
            foreach (var stem in checkInStems)
            {
                topics.Add(stem.Replace("{time}", time));
            }
        }

        topics.AddRange(new[]
        {
            "If your week were a weather forecast, what would it be?",
            "If your current workload were a weather forecast, what would it be?",
            "If your energy level were a battery percentage, what would it be?",
            "If your focus were a color, what color would it be?",
            "If your workday were a movie genre, what would it be?",
            "If your calendar were a traffic report, what would it say?",
            "If your to-do list were a playlist, what would be on it?",
            "If your week had a theme song, what would it be?",
            "What is one word that describes your focus today?",
            "What is one word that describes your energy right now?",
            "What is one word that describes your workload this week?",
            "What is one word that describes your mood today?",
            "What is one word that describes your progress this sprint?",
            "What is one word that describes your calendar this week?",
            "What is one word that describes your motivation today?",
            "What is one word that describes your workspace right now?",
            "What is one thing about your calendar that is working well?",
            "What is one small change that would improve your calendar?",
            "What is one thing about your to-do list that is working well?",
            "What is one small change that would improve your to-do list?",
            "What is one thing about your workspace that is working well?",
            "What is one small change that would improve your workspace?",
            "What is one thing about your meeting load that is working well?",
            "What is one small change that would improve your meeting load?",
            "What is one thing about your note-taking that is working well?",
            "What is one small change that would improve your note-taking?",
            "What is one thing you appreciate about your morning routine?",
            "What is one small tweak you could make to your morning routine?",
            "What is one thing you appreciate about your workspace setup?",
            "What is one small tweak you could make to your workspace setup?",
            "What is one thing you appreciate about your breaks?",
            "What is one small tweak you could make to your breaks?",
            "What is one thing you appreciate about your planning habit?",
            "What is one small tweak you could make to your planning habit?",
            "What is one thing you appreciate about your end-of-day routine?",
            "What is one small tweak you could make to your end-of-day routine?",
            "What is one thing you are excited about today?",
            "What is one thing you hope goes smoothly today?",
            "What is one thing that would make today better?",
            "What is one thing you want to finish before you log off?",
            "What is one thing you want to leave for tomorrow?",
            "What is one thing you are overthinking right now?",
            "What is one thing you are ready to ask for help with?",
            "What is one thing you have already checked off today?",
            "What is one thing that made your morning easier?",
            "What is one thing that made your morning harder?",
            "What is one thing you are curious about this week?",
            "What is one thing you want to learn next?",
            "What is one thing you want to practice more?",
            "What is one thing you want to stop overcomplicating?",
            "What is one thing you can make simpler today?",
            "What is one thing that helped you start today?",
            "What is one thing that helped you stay on track this week?",
            "What is one thing that pulled you off track this week?",
            "What is one small win you want to remember from today?",
            "What is one thing you are looking forward to after work?",
            "What is one thing you want to celebrate before the next sprint?",
            "What is one thing you are doing differently than last month?",
            "What is one thing you want to keep from this week?",
            "What is one thing you want to release from this week?",
            "What is one thing you need more of right now?",
            "What is one thing you need less of right now?",
            "What is one thing that makes you feel prepared?",
            "What is one thing that helps you reset after a busy meeting?",
            "What is one thing that helps you switch tasks?",
            "What is one thing that helps you finish the day well?",
            "What is one thing you are ready to hand off?",
            "What is one thing you would love to automate?",
            "What is one thing you would never want to automate?",
            "What is one thing you are glad you tried?",
            "What is one thing you would try again?",
            "What is one thing you are proud of saying no to?",
            "What is one thing you want to say yes to more often?",
            "What is the best piece of advice you have received that has kept you going?",
            "What is one thing that always helps you get back into focus?",
            "What is a small ritual that makes your workday better?",
            "What is the most interesting place you have worked from?",
            "What is one thing you are looking forward to this month?",
            "What is a challenge you solved recently that you are proud of?"
        });

        return Unique(topics);
    }

    private static List<string> TeamTopics()
    {
        var topics = new List<string>();
        var teamAspects = new[]
        {
            "communication",
            "planning",
            "code reviews",
            "pairing",
            "knowledge sharing",
            "decision making",
            "meetings",
            "documentation",
            "handoffs",
            "feedback",
            "problem solving",
            "celebrating wins"
        };
        foreach (var aspect in teamAspects)
        {
            topics.Add($"What is one thing our team does well with {aspect}?");
            topics.Add($"What is one thing that would make our team's {aspect} smoother?");
            topics.Add($"What is one small experiment that could improve our team's {aspect}?");
            topics.Add($"What is one thing that makes {aspect} harder than it needs to be?");
            topics.Add($"How could we make {aspect} more enjoyable?");
        }

        var teamActions = new[]
        {
            "share updates",
            "run meetings",
            "review work",
            "make decisions",
            "solve problems",
            "plan work",
            "share ideas",
            "ask for help",
            "celebrate wins",
            "wrap up a sprint"
        };
        foreach (var action in teamActions)
        {
            topics.Add($"What makes it easiest for the team to {action}?");
            topics.Add($"What is one thing the team could try when we need to {action}?");
            topics.Add($"How could we make {action} more collaborative?");
        }

        var teamTimes = new[] { "this week", "this sprint", "this month", "recently" };
        var teamMoments = new[]
        {
            "What is something the team handled well {time}?",
            "What is a small team win you want to celebrate from {time}?",
            "What did the team learn together {time}?",
            "What is one thing the team should keep doing {time}?",
            "What is one thing the team could improve together {time}?",
            "What is one team moment from {time} that made you smile?"
        };
        foreach (var time in teamTimes)
        {
            foreach (var moment in teamMoments)
            {
                topics.Add(moment.Replace("{time}", time));
            }
        }

        topics.AddRange(new[]
        {
            "What is one thing the team could do to make meetings more useful?",
            "What is one phrase the team uses that makes you smile?",
            "What is one thing the team does that makes hard days easier?",
            "What is one unwritten team rule that works well?",
            "What is one thing the team should say no to more often?",
            "What is one thing we should try in our next meeting?",
            "What is one thing the team should keep simple?",
            "What is one thing that helps the team stay aligned?",
            "What is one thing the team could do to share context faster?",
            "What is one thing the team could do to reduce confusion?",
            "What is one thing the team could do to make decisions faster?",
            "What is one thing that keeps the team connected while working remotely?",
            "What is one thing the team could do to make collaboration lighter?",
            "What is one thing the team should keep doing after a hard week?",
            "What is one thing the team could try to make retros more engaging?",
            "What is one thing that helps the team recover from a mistake?",
            "What is one thing the team could do to make priorities clearer?",
            "What is one thing the team could do to make pairing more fun?",
            "What is one thing the team could do to share wins earlier?",
            "What is one thing that makes a team feel safe to speak up?",
            "What is one thing the team could do to welcome new ideas?",
            "What is one thing the team could try when a discussion gets stuck?",
            "What is one thing that makes team meetings feel worthwhile?",
            "What is one thing the team could do to share credit more often?",
            "What is one thing the team could do to make handoffs easier?",
            "What is one thing that makes it easy to ask the team for help?",
            "What is one thing the team could do to make planning clearer?",
            "What is one thing the team could do to make reviews smoother?",
            "What is one thing the team could do to make demos more engaging?",
            "What is one thing the team could do to make retros more useful?",
            "What is one thing the team could do to make documentation easier to find?",
            "What is one thing the team could do to make knowledge sharing more regular?",
            "What is one thing the team could do to make feedback feel safer?",
            "What is one thing the team could do to make celebrations more fun?",
            "What is one thing the team could do to make handovers clearer?",
            "What is one thing the team could do to make decisions more transparent?",
            "What is one thing the team could do to make priorities easier to see?",
            "What is one thing the team could do to make blockers visible sooner?",
            "What is one thing the team could do to make progress easier to track?",
            "What is one thing the team could do to make meetings shorter?",
            "What is one thing the team could do to make meetings more focused?",
            "What is one thing the team could do to make async updates clearer?",
            "What is one thing the team could do to make shared notes more useful?",
            "What is one thing the team could do to make planning more collaborative?",
            "What is one thing the team could do to make reviews more constructive?",
            "What is one thing the team could do to make onboarding smoother?",
            "What is one thing the team could do to make work visible earlier?",
            "What is one thing the team could do to make handoffs less repetitive?",
            "What is one thing the team could do to make retros feel lighter?",
            "What is one thing the team could do to make demos easier to prepare?",
            "What is one thing the team could do to make stand-ups more useful?",
            "What is one thing the team could do to make planning less rushed?",
            "What is one thing the team could do to make refinement more productive?",
            "What is one thing the team could do to make release days calmer?",
            "What is one thing the team could do to make testing easier?",
            "What is one thing the team could do to make documentation less stale?",
            "What is one thing the team could do to make shared calendars clearer?",
            "What is one thing the team could do to make interruptions easier to manage?",
            "What is one thing the team could do to make focus time easier to protect?",
            "What is one thing the team could do to make progress updates more consistent?",
            "What is one thing the team could do to make decisions easier to revisit?",
            "What is one thing the team could do to make handoffs more visual?",
            "What is one thing the team could do to make meetings easier to prepare for?",
            "What is one thing the team could do to make meetings easier to wrap up?",
            "What is one thing the team could do to make actions easier to follow through on?",
            "What is one thing the team could do to make shared goals clearer?",
            "What is one thing the team could do to make shared priorities easier to adjust?",
            "What is one thing the team could do to make risks easier to discuss?",
            "What is one thing the team could do to make ideas easier to share?",
            "What is one thing the team could do to make concerns easier to raise?",
            "What is one thing the team could do to make decisions easier to explain?"
        });

        return Unique(topics);
    }

    private static List<string> SprintTopics()
    {
        var topics = new List<string>();
        var sprintNow = new[] { "this sprint", "this week", "this month", "the last sprint", "the current sprint" };
        var sprintNowStems = new[]
        {
            "What is one thing you want to celebrate from {ctx}?",
            "What is one lesson you are taking from {ctx}?",
            "What is one thing that helped delivery in {ctx}?",
            "What is one thing that slowed delivery in {ctx}?",
            "What is one thing you are proud of from {ctx}?",
            "What is one thing you want to keep doing from {ctx}?",
            "What is one thing that surprised you during {ctx}?",
            "What is one thing that gave the team momentum in {ctx}?",
            "What is one thing that drained momentum in {ctx}?",
            "What is one blocker from {ctx} that still needs attention?",
            "What is one thing you would do differently after {ctx}?",
            "What is one thing you wish had more time in {ctx}?",
            "What is one thing you want to make easier next time after {ctx}?",
            "What is one small experiment you would try after {ctx}?",
            "What is one team win from {ctx} that deserves a shoutout?"
        };
        foreach (var context in sprintNow)
        {
            foreach (var stem in sprintNowStems)
            {
                topics.Add(stem.Replace("{ctx}", context));
            }
        }

        var sprintNext = new[] { "the next sprint", "next week", "the next release", "the next planning session", "the next demo" };
        var sprintNextStems = new[]
        {
            "What is one goal you are most excited about for {ctx}?",
            "What is one risk you see for {ctx}?",
            "What is one thing you want to try in {ctx}?",
            "What is one thing you want to protect time for in {ctx}?",
            "What is one thing you are curious about for {ctx}?",
            "What is one thing you want to make easier in {ctx}?",
            "What is one thing you want to prepare for {ctx}?",
            "What is one thing you hope goes smoothly in {ctx}?",
            "What is one small experiment you want to run in {ctx}?",
            "What is one thing you want to say no to in {ctx}?"
        };
        foreach (var context in sprintNext)
        {
            foreach (var stem in sprintNextStems)
            {
                topics.Add(stem.Replace("{ctx}", context));
            }
        }

        var deliveryTopics = new[]
        {
            "planning",
            "estimating",
            "refining",
            "testing",
            "deploying",
            "code reviews",
            "bug fixing",
            "documentation",
            "handovers",
            "retrospectives",
            "daily stand-ups",
            "demo prep"
        };
        foreach (var deliveryTopic in deliveryTopics)
        {
            topics.Add($"What is one thing that makes {deliveryTopic} smoother for you?");
            topics.Add($"What is one thing that makes {deliveryTopic} harder than it should be?");
            topics.Add($"What is one small improvement we could try for {deliveryTopic}?");
            topics.Add($"What is one thing we do well with {deliveryTopic}?");
        }

        var ceremonies = new[] { "stand-up", "planning", "refinement", "retro", "demo", "review" };
        foreach (var ceremony in ceremonies)
        {
            topics.Add($"What is one thing that would make {ceremony} more useful?");
            topics.Add($"What is one thing you like about {ceremony}?");
            topics.Add($"What is one thing you would change about {ceremony}?");
            topics.Add($"What is one small experiment to try in {ceremony}?");
        }

        topics.AddRange(new[]
        {
            "What is one thing that helped you deliver quality work this sprint?",
            "What is one thing that made this sprint feel longer than usual?",
            "What is one thing that made this sprint feel shorter than usual?",
            "What is one thing you would tell the team before the next sprint starts?",
            "What is one thing you need from the team to hit the next milestone?",
            "What is one thing you want to finish before the next review?",
            "What is one thing that should be split into a smaller task?",
            "What is one thing that is clearer now than it was at sprint start?",
            "What is one thing that is still unclear?",
            "What is one thing you want to double-check before release?",
            "What is one thing that would make release day calmer?",
            "What is one thing that makes testing easier?",
            "What is one thing that makes testing harder?",
            "What is one thing that makes code review easier?",
            "What is one thing that makes code review slower?",
            "What is one thing you want to document before the sprint ends?",
            "What is one thing you wish had been documented earlier?",
            "What is one thing you want to demo next?",
            "What is one thing you are glad the team tested?",
            "What is one thing you are glad the team questioned?",
            "What is one thing that would help the team estimate better?",
            "What is one thing that would help the team refine better?",
            "What is one thing that would help the team plan better?",
            "What is one thing that would help the team focus better?",
            "What is one thing you want to protect from scope creep?",
            "What is one thing you want to keep out of the next sprint?",
            "What is one thing you want to bring into the next sprint?",
            "What is one thing you want to try again?",
            "What is one thing you want to retire?",
            "What is one thing that makes a deadline feel manageable?",
            "What is one thing that makes a deadline feel stressful?",
            "What is one thing that helps you prioritize?",
            "What is one thing that helps you break down a big task?",
            "What is one thing that helps you unblock yourself?",
            "What is one thing that helps you ask for help sooner?",
            "What is one thing that helps you share progress earlier?",
            "What is one thing that helps you spot risk earlier?",
            "What is one thing that helps you celebrate progress?",
            "What is one thing you are ready to hand over after this sprint?",
            "What is one thing you want to simplify before the next sprint?",
            "What is one thing you want to clarify before the next sprint?",
            "What is one thing you want to improve in the next sprint?",
            "What is one thing you want to learn before the next release?",
            "What is one thing you want to test earlier next time?",
            "What is one thing you want to review sooner next time?",
            "What is one thing you want to share sooner next time?",
            "What is one thing you want to decide sooner next time?",
            "What is one thing you want to celebrate earlier next time?",
            "What is one thing you want to keep an eye on next sprint?",
            "What is one thing you want to try pairing on next sprint?",
            "What is one thing you want to spend more time on next sprint?",
            "What is one thing you want to spend less time on next sprint?",
            "What is one thing that would help the team stay motivated?",
            "What is one thing that would help the team stay focused?",
            "What is one thing that would help the team communicate better?",
            "What is one thing that would help the team prepare better?",
            "What is one thing that would help the team wrap up better?",
            "What is one thing that would help the team celebrate better?",
            "What is one thing that would help the team learn faster?",
            "What is one thing that would help the team improve continuously?"
        });

        return Unique(topics);
    }

    private static List<string> FunnyTopics()
    {
        var topics = new List<string>();
        var funnyThings = new[]
        {
            "a meeting",
            "a code review",
            "a stand-up",
            "a bug fix",
            "a deployment",
            "a retro",
            "a demo",
            "a sprint",
            "a pull request",
            "a status update"
        };
        foreach (var thing in funnyThings)
        {
            topics.Add($"If {thing} were a movie, what would its title be?");
            topics.Add($"If {thing} had a theme song, what would it be?");
            topics.Add($"What would you name a sitcom about {thing}?");
            topics.Add($"If you could give {thing} a mascot, what would it be?");
            topics.Add($"What is one fun way to make {thing} more enjoyable?");
            topics.Add($"What would you rename {thing} to make it sound more exciting?");
        }

        topics.AddRange(new[]
        {
            "What is your favorite work snack?",
            "What is the weirdest question you have ever asked at work?",
            "What is the best desk setup you have seen?",
            "What is the funniest thing on your desk right now?",
            "What is the most used emoji in your work chat?",
            "What is the funniest work status you have seen?",
            "What is the longest you have stared at a screen before solving a bug?",
            "What is the funniest word to say in a meeting?",
            "What is the best meal you have eaten while working?",
            "What is the strangest place you have taken a work call?",
            "What is the funniest thing a computer has told you?",
            "What is the best calendar invite title you could invent?",
            "What is the most satisfying sound in your workday?",
            "What is the funniest excuse for being late to a meeting?",
            "What is your most-used shortcut and why?",
            "What is the weirdest file extension you have worked with?",
            "What is the funniest thing you have written in a commit message?",
            "What is the best name for a robot coworker?",
            "What is the funniest thing you have seen in a team chat?",
            "What is your karaoke song for the next team offsite?",
            "What is the funniest advice you have received at work?",
            "What is the funniest thing you believed about your job as a junior?",
            "What is your most irrational coding superstition?",
            "What is the funniest thing you have seen on a whiteboard?",
            "What is the best harmless prank you could pull in a sprint review?",
            "What is the funniest way you have described a bug to a non-technical colleague?",
            "What is the funniest nickname you have given a tool or script?",
            "What is the funniest thing you have seen in a status report?",
            "What is the weirdest thing you have done to make a demo work?",
            "What is the funniest bug report you have read?",
            "What is the funniest thing you have seen in a code comment?",
            "What is the funniest way you have explained a delay?",
            "What is the weirdest requirement you have ever received?",
            "What is the best name for a troubleshooting guide?",
            "What is the funniest thing you have seen in an incident channel?",
            "What is your favorite silly team tradition idea?",
            "What is the weirdest sticker or emoji you want on your laptop?",
            "What is the funniest thing you have seen on a dashboard?",
            "What is the funniest name you have given to an internal tool?",
            "What is the funniest thing you have seen in a backlog?",
            "What is the funniest thing you have seen in a retrospective?",
            "What is the funniest thing you have seen in a stand-up?",
            "What is the funniest thing you have seen during a release?",
            "What is the funniest thing you have seen in a test name?",
            "What is the funniest thing you have seen in a branch name?",
            "What is the funniest thing you have seen in a ticket title?",
            "What is the funniest thing you have seen in a pull request description?",
            "What is the funniest thing you have seen in a meeting agenda?",
            "What is the funniest thing you have seen in a demo script?",
            "What is the funniest bug you have seen recently?",
            "What is your most memorable 'it works on my machine' moment?",
            "What is the weirdest variable or file name you have seen?",
            "What is the funniest comment you have found in code?",
            "What is the best accidental shortcut you have discovered?",
            "What is the funniest typo you have made at work?",
            "What is the best unintentional side effect you have created?",
            "What is the funniest excuse a computer gave you?",
            "What is the weirdest status message you have seen?",
            "What is the best quick fix that became permanent?",
            "What is the best title for your last debug session?",
            "What is the weirdest method name you have encountered?",
            "What is the funniest debug print you have written?",
            "What is the best harmless surprise you have seen at work?",
            "What is the funniest auto-correct fail you have seen at work?",
            "What is the most creative thing you have done to avoid a meeting?",
            "What is the funniest thing you have seen in a shared document?",
            "What is the funniest thing you have seen in a spreadsheet?",
            "What is the weirdest browser tab you have open right now?",
            "What is your funniest meeting background idea?",
            "What is the best name for a meeting that could have been an email?",
            "What is the funniest thing that has happened on a video call?",
            "What is the weirdest thing you have used as a makeshift desk?",
            "What is the funniest thing you have heard during a stand-up?",
            "What is the funniest thing you have seen in a release note?",
            "What is the funniest thing you have seen in a changelog?",
            "What is the funniest thing you have seen in a README?",
            "What is the funniest thing you have seen in an error message?",
            "What is the funniest thing you have seen in a login screen?",
            "What is the funniest thing you have seen in a loading spinner?",
            "What is the funniest thing you have seen in a placeholder?",
            "What is the funniest thing you have seen in a test fixture?",
            "What is the funniest thing you have seen in a sample dataset?",
            "What is the best name for a fictional software release?",
            "What is the best name for a fictional productivity app?",
            "What is the best name for a fictional debugging tool?",
            "What is the best name for a fictional team mascot?",
            "What is the best name for a fictional coffee blend?",
            "What is the best name for a fictional snack?",
            "What is the best name for a fictional board game?",
            "What is the best name for a fictional holiday?",
            "What is the best name for a fictional weather event?",
            "What is the best name for a fictional dance move?",
            "What is the best name for a fictional sandwich?",
            "What is the best name for a fictional theme park ride?"
        });

        return Unique(topics);
    }

    private static List<string> GetToKnowYouTopics()
    {
        var topics = new List<string>();
        var favorites = new[]
        {
            "movie",
            "book",
            "song",
            "meal",
            "dessert",
            "snack",
            "drink",
            "board game",
            "video game",
            "podcast",
            "weekend activity",
            "place to visit",
            "childhood cartoon",
            "season",
            "holiday"
        };
        foreach (var favorite in favorites)
        {
            topics.Add($"What is your favorite {favorite}?");
        }

        var recommendations = new[]
        {
            "movie",
            "book",
            "song",
            "meal",
            "snack",
            "board game",
            "video game",
            "podcast",
            "show",
            "place to visit",
            "weekend activity",
            "relaxing activity"
        };
        foreach (var item in recommendations)
        {
            topics.Add($"What is a {item} you would recommend to the team?");
        }

        var activities = new[]
        {
            "cooking",
            "travelling",
            "reading",
            "playing games",
            "listening to music",
            "exercising",
            "drawing",
            "building things",
            "exploring new places",
            "learning new skills",
            "watching movies",
            "spending time outdoors",
            "meeting friends",
            "taking photos",
            "trying new food"
        };
        foreach (var activity in activities)
        {
            topics.Add($"What do you enjoy most about {activity}?");
            topics.Add($"What is one thing that makes {activity} more fun?");
        }

        topics.AddRange(new[]
        {
            "If you could visit any place, where would you go?",
            "If you could learn any skill, what would it be?",
            "If you could have any superpower, what would it be?",
            "If you could start any hobby, what would you try?",
            "If you could live in any era, when would you choose?",
            "If you could work from anywhere, where would you go?",
            "If you could take any vacation, where would you go?",
            "If you could master any instrument, what would it be?",
            "If you could solve any everyday problem, what would it be?",
            "If you could teach any class, what would it be about?",
            "If you could build anything, what would you build?",
            "If you could read any book again for the first time, which would it be?",
            "If you could have dinner with any fictional character, where would you meet?",
            "If you could visit any fictional place, where would you go?",
            "If you could invent a new holiday, what would it celebrate?",
            "What is one thing people might not know about you?",
            "What is your ideal way to spend a Saturday?",
            "What is a skill you would love to learn?",
            "What is the best trip you have taken?",
            "What is a hobby you want to try?",
            "What is your go-to karaoke song?",
            "What is the best meal you have had this year?",
            "What is a book or movie that surprised you?",
            "What is something you are proud of outside work?",
            "What is a tradition you love?",
            "What is a podcast or show you would recommend?",
            "What is your favorite way to celebrate a win?",
            "What is the best advice you have ever given?",
            "What is one thing you cannot start your day without?",
            "What is a place you want to visit next?",
            "What is a small thing that always makes your day?",
            "What is a game you always enjoy playing?",
            "What is something new you tried recently?",
            "What is a topic you could talk about for hours?",
            "What is a hobby you had as a child?",
            "What is the most interesting thing you learned this year?",
            "What is your favorite way to spend a rainy day?",
            "What is something you have always wanted to try?",
            "What is one thing you would do with a free afternoon?",
            "What is a food you could eat every day?",
            "What is a movie you can rewatch anytime?",
            "What is a song that always makes you happy?",
            "What is a place that feels relaxing to you?",
            "What is a small goal you have outside work?",
            "What is something you are learning just for fun?",
            "What is a game you played recently?",
            "What is a book you recommend to everyone?",
            "What is the best concert or event you attended?",
            "What is a subject you loved in school?",
            "What is one thing you enjoy about your hometown?",
            "What is a routine that helps you relax?",
            "What is a meal you love to cook?",
            "What is a dessert you always say yes to?",
            "What is a drink you always order?",
            "What is a sport or activity you want to try?",
            "What is a museum or exhibit you loved?",
            "What is a fictional character you relate to?",
            "What is something that always makes you laugh?",
            "What is a phrase you say often?",
            "What is a smell that brings back a good memory?",
            "What is a sound that makes you feel calm?",
            "What is a color you love right now?",
            "What is something you collect?",
            "What is a pet you have or would like to have?",
            "What is a fun fact about where you live?",
            "What is a language you would like to speak?",
            "What is something you are looking forward to outside work?",
            "What is one thing that makes you feel appreciated?",
            "What is one thing that makes you feel energized?",
            "What is one thing that helps you recharge?",
            "What is something you are grateful for today?",
            "What is one thing that always cheers you up?",
            "What is a simple pleasure you enjoy?",
            "What is one thing you do to celebrate small wins?",
            "What is something you are curious about?",
            "What is one thing you have changed your mind about recently?",
            "What is a tradition you want to start?",
            "What is a tradition you want to keep?",
            "What is a gift you loved receiving?",
            "What is a gift you loved giving?",
            "What is a compliment you remember?",
            "What is something you are proud of learning?",
            "What is one thing that makes you feel creative?",
            "What is a quote or motto you like?",
            "What is a question you love asking people?",
            "What is something you find oddly satisfying?",
            "What is something you find funny every time?",
            "What is a small thing that makes you feel productive?",
            "What is one thing you do when you need inspiration?",
            "What is one thing you do when you need a break?",
            "What is one thing you do when you need to focus?",
            "What is one thing you do when you need to reset?",
            "What is one thing you always pack for a trip?",
            "What is one thing you always keep nearby while working?",
            "What is one thing you love about weekends?",
            "What is one thing you love about mornings?",
            "What is one thing you love about evenings?",
            "What is one thing you want to learn in the next year?",
            "What is one thing you want to try in the next year?",
            "What is one thing you want to see in the next year?"
        });

        return Unique(topics);
    }
}
