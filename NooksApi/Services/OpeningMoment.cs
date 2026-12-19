namespace NooksApi.Services;

public readonly record struct OpeningMoment(DayOfWeek Day, DayOfWeek PreviousDay, TimeOnly Time);
