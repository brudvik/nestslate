namespace NestSlate.Domain.Lists;

/// <summary>What a family list is for; it decides how screens show it.</summary>
public enum ListKind
{
    /// <summary>Things to buy: screens show what is left.</summary>
    Shopping = 0,

    /// <summary>Chores, each perhaps for one member: screens show each member's progress and next task.</summary>
    Tasks = 1,
}
