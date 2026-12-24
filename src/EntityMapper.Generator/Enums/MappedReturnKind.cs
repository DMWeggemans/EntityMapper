namespace EntityMapper.Generator.Enums
{
    public enum MappedReturnKind
    {
        PassThrough = 0,
        Entity = 1,
        TaskOfEntity = 2,
        TaskOfList = 3,
        TaskOfReadOnlyList = 4,
        TaskOfEnumerable = 5,
        Queryable = 6,
        Enumerable = 7,
        List = 8
    }
}
