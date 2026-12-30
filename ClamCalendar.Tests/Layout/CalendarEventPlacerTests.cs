namespace ClamCalendar.Tests.Layout;

public sealed class CalendarEventPlacerTests
{
    [Fact]
    public void EventsOnDifferentDaysShareTheFirstSlot()
    {
        // Arrange
        var candidates = new[] { Candidate("a", 0, 0), Candidate("b", 1, 3), Candidate("c", 4, 6) };

        // Act
        var placement = CalendarEventPlacer.Place(candidates, 0);

        // Assert
        Assert.Equal(1, placement.SlotCount);
        Assert.All(placement.Placements, static x => Assert.Equal(0, x.Slot));
        Assert.All(placement.HiddenCounts, static x => Assert.Equal(0, x));
    }

    [Fact]
    public void OverlappingEventsTakeTheNextFreeSlot()
    {
        // Arrange
        var candidates = new[] { Candidate("a", 0, 2), Candidate("b", 2, 4), Candidate("c", 3, 3), Candidate("d", 5, 6) };

        // Act
        var placement = CalendarEventPlacer.Place(candidates, 0);

        // Assert
        Assert.Equal(2, placement.SlotCount);
        Assert.Equal(0, Find(placement, "a").Slot);
        Assert.Equal(1, Find(placement, "b").Slot);
        Assert.Equal(0, Find(placement, "c").Slot);
        Assert.Equal(0, Find(placement, "d").Slot);
    }

    [Fact]
    public void LongerEventsArePlacedFirstAtTheSameStart()
    {
        // Arrange
        var candidates = new[] { Candidate("short", 1, 1), Candidate("long", 1, 5), Candidate("later", 0, 0) };

        // Act
        var placement = CalendarEventPlacer.Place(candidates, 0);

        // Assert
        Assert.Equal("later", placement.Placements[0].Event.Key);
        Assert.Equal("long", placement.Placements[1].Event.Key);
        Assert.Equal(0, placement.Placements[1].Slot);
        Assert.Equal("short", placement.Placements[2].Event.Key);
        Assert.Equal(1, placement.Placements[2].Slot);
        Assert.Equal(5, placement.Placements[1].ColumnSpan);
    }

    [Fact]
    public void MaxVisibleSlotsHidesTheOverflowAndCountsItPerColumn()
    {
        // Arrange
        var candidates = new[] { Candidate("a", 0, 6), Candidate("b", 0, 3), Candidate("c", 0, 1), Candidate("d", 5, 6) };

        // Act
        var placement = CalendarEventPlacer.Place(candidates, 2);

        // Assert
        Assert.Equal(2, placement.SlotCount);
        Assert.Equal(3, placement.Placements.Count);
        Assert.Equal(1, Find(placement, "d").Slot);
        Assert.DoesNotContain(placement.Placements, static x => x.Event.Key == "c");
        Assert.Equal([1, 1, 0, 0, 0, 0, 0], placement.HiddenCounts);
        Assert.Equal(3, placement.Events[0].Count);
        Assert.Equal(2, placement.Events[6].Count);
        Assert.Single(placement.Events[4]);
    }

    [Fact]
    public void TheLastFittingSlotOfADayWithHiddenEventsBecomesTheOverflowRow()
    {
        // Arrange
        var candidates = new[] { Candidate("a", 0, 0), Candidate("b", 0, 0), Candidate("c", 0, 0), Candidate("d", 0, 0), Candidate("e", 1, 1), Candidate("f", 1, 1), Candidate("g", 1, 1) };

        // Act
        var placement = CalendarEventPlacer.Place(candidates, 0, 3);

        // Assert
        Assert.Equal([2, 0, 0, 0, 0, 0, 0], placement.HiddenCounts);
        Assert.Equal(["a", "b", "e", "f", "g"], placement.Placements.Select(static x => x.Event.Key));
        Assert.Equal(2, placement.OverflowSlot);
        Assert.Equal(3, placement.SlotCount);
    }

    [Fact]
    public void AnEventThatDoesNotFitOnOneDayIsHiddenOnAllItsDays()
    {
        // Arrange
        var candidates = new[] { Candidate("a", 0, 1), Candidate("b", 0, 1), Candidate("c", 0, 0), Candidate("d", 1, 2), Candidate("e", 2, 3), Candidate("f", 3, 3) };

        // Act
        var placement = CalendarEventPlacer.Place(candidates, 0, 2);

        // Assert
        Assert.Equal([2, 2, 1, 0, 0, 0, 0], placement.HiddenCounts);
        Assert.Equal(["a", "e", "f"], placement.Placements.Select(static x => x.Event.Key));
        Assert.Equal(1, placement.OverflowSlot);
    }

    [Theory]
    [InlineData(2, 0, 2, 2)]
    [InlineData(2, 5, 2, 2)]
    [InlineData(2, 3, 2, 2)]
    [InlineData(2, 2, 1, 1)]
    [InlineData(4, 3, 2, 2)]
    [InlineData(0, 4, 3, 3)]
    [InlineData(0, 1, 0, 0)]
    public void TheSmallerOfTheLimitAndTheFittingSlotsIsUsed(int maximum, int fitting, int shown, int overflowSlot)
    {
        // Arrange
        var candidates = Enumerable.Range(0, 10).Select(static i => Candidate($"e{i}", 2, 2)).ToArray();

        // Act
        var placement = CalendarEventPlacer.Place(candidates, maximum, fitting);

        // Assert
        Assert.Equal(shown, placement.Placements.Count);
        Assert.Equal(10 - shown, placement.HiddenCounts[2]);
        Assert.Equal(overflowSlot, placement.OverflowSlot);
    }

    [Fact]
    public void EveryEventIsEitherShownWithoutOverlapOrCounted()
    {
        for (var pattern = 0; pattern < 200; pattern++)
        {
            for (var maximum = 0; maximum <= 4; maximum++)
            {
                for (var fitting = 0; fitting <= 6; fitting++)
                {
                    // Arrange
                    var candidates = Enumerable.Range(0, 1 + (pattern % 17)).Select(i => Pattern(i, pattern)).ToArray();

                    // Act
                    var placement = CalendarEventPlacer.Place(candidates, maximum, fitting);

                    // Assert
                    for (var column = 0; column < CalendarEventPlacer.DaysPerWeek; column++)
                    {
                        var slots = placement.Placements.Where(x => (x.StartColumn <= column) && (x.EndColumn >= column)).Select(static x => x.Slot).ToArray();
                        var hidden = placement.HiddenCounts[column];
                        Assert.Equal(placement.Events[column].Count, slots.Length + hidden);
                        Assert.Equal(slots.Length, slots.Distinct().Count());
                        Assert.All(slots, x => Assert.True((maximum == 0) || (x < maximum)));
                        Assert.All(slots, x => Assert.True((fitting == 0) || (x < fitting)));
                        Assert.True((hidden == 0) || slots.All(x => x < placement.OverflowSlot));
                        Assert.True((hidden == 0) || (fitting == 0) || (placement.OverflowSlot < fitting));
                    }
                }
            }
        }
    }

    [Fact]
    public void ContinuationFlagsAreCopiedToThePlacement()
    {
        // Arrange
        var candidates = new[] { new CalendarEventCandidate(Event("a"), 0, 6, true, true) };

        // Act
        var placement = CalendarEventPlacer.Place(candidates, 0);

        // Assert
        var single = Assert.Single(placement.Placements);
        Assert.True(single.ContinuesFromPreviousWeek);
        Assert.True(single.ContinuesToNextWeek);
        Assert.Equal(6, single.EndColumn);
    }

    [Fact]
    public void EmptyInputReturnsTheSharedEmptyPlacement()
    {
        // Act
        var placement = CalendarEventPlacer.Place([], 3);

        // Assert
        Assert.Same(CalendarWeekPlacement.Empty, placement);
        Assert.Empty(placement.Placements);
        Assert.Equal(0, placement.SlotCount);
        Assert.Equal(7, placement.Events.Count);
        Assert.All(placement.Events, static x => Assert.Empty(x));
    }

    [Fact]
    public void InvalidColumnsAreRejected()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(static () => CalendarEventPlacer.Place([Candidate("a", 3, 7)], 0));
        Assert.Throws<ArgumentException>(static () => CalendarEventPlacer.Place([Candidate("a", 4, 3)], 0));
        Assert.Throws<ArgumentOutOfRangeException>(static () => CalendarEventPlacer.Place([Candidate("a", 0, 0)], -1));
    }

    private static CalendarEventPlacement Find(CalendarWeekPlacement placement, string key) =>
        placement.Placements.Single(x => x.Event.Key == key);

    private static CalendarEventCandidate Candidate(string key, int start, int end) =>
        new(Event(key), start, end, false, false);

    private static CalendarEventCandidate Pattern(int index, int pattern)
    {
        var start = ((index * 5) + (pattern * 3) + (index * pattern)) % CalendarEventPlacer.DaysPerWeek;
        var span = ((index * 7) + (pattern / 7)) % 4;
        return Candidate($"e{index}", start, Math.Min(CalendarEventPlacer.DaysPerWeek - 1, start + span));
    }

    private static CalendarEvent Event(string key) =>
        new() { Key = key, Title = key, StartDate = new DateOnly(2026, 9, 1), EndDate = new DateOnly(2026, 9, 1) };
}
