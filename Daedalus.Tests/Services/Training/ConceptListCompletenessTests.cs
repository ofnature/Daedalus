using System.Reflection;
using Daedalus.Services.Training;

namespace Daedalus.Tests.Services.Training;

/// <summary>Every concept constant a job defines must be in its AllConcepts list, or it never counts toward progress.</summary>
public class ConceptListCompletenessTests
{
    public static TheoryData<string> ConceptClasses()
    {
        var data = new TheoryData<string>();
        foreach (var type in ConceptTypes())
            data.Add(type.Name);
        return data;
    }

    private static IEnumerable<Type> ConceptTypes() => typeof(NinConcepts).Assembly.GetTypes()
        .Where(t => t.IsClass && t.IsAbstract && t.IsSealed && t.Name.EndsWith("Concepts")
                    && t.GetField("AllConcepts", BindingFlags.Public | BindingFlags.Static) != null);

    [Fact]
    public void ConceptClassesAreFound()
    {
        Assert.Contains(ConceptTypes(), t => t == typeof(NinConcepts));
    }

    [Theory]
    [MemberData(nameof(ConceptClasses))]
    public void AllConcepts_ListsEveryConstant(string typeName)
    {
        var type = ConceptTypes().Single(t => t.Name == typeName);
        var listed = (string[])type.GetField("AllConcepts", BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;
        var constants = type.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!);

        Assert.Empty(constants.Except(listed));
    }
}
