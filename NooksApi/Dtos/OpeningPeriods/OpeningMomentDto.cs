namespace NooksApi.Dtos.OpeningPeriods;

public readonly record struct OpeningMomentDto(DayOfWeek Day, DayOfWeek PreviousDay, TimeOnly Time);
