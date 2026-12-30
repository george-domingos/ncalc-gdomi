using NCalc.Exceptions;
using NCalc.Helpers;

namespace NCalc.Tests;

public class LegacyScorbCompatibilityTests
{
    private const ExpressionOptions Legacy = ExpressionOptions.PreserveLegacyScorbBehavior;

    [Test]
    [Arguments("'05' = 5", false, true)]
    [Arguments("true = 'true'", false, true)]
    [Arguments("2.0 in (1, 2, 3)", false, true)]
    [Arguments("in('05', 5, 6)", false, true)]
    [Arguments("'2' in (1, 2, 3)", true, true)]
    public async Task ShouldPreserveLegacyComparisonAndMembership(string formula, bool legacy, bool current)
    {
        await Assert.That(new Expression(formula, Legacy).Evaluate<bool>()).IsEqualTo(legacy);
        await Assert.That(new Expression(formula).Evaluate<bool>()).IsEqualTo(current);
    }

    [Test]
    public async Task ShouldUseTheLegacyComparisonForNonConvertibleDomainValues()
    {
        var legacy = new Expression("[domain] > 'a'", Legacy);
        var current = new Expression("[domain] > 'a'");
        legacy.Parameters["domain"] = current.Parameters["domain"] = new object();

        var error = Assert.Throws<NCalcEvaluationException>(() => legacy.Evaluate());
        await Assert.That(error.InnerException).IsTypeOf<InvalidCastException>();
        await Assert.That(current.Evaluate()).IsTypeOf<bool>();
    }

    [Test]
    public async Task ShouldRejectNewSyntaxAndBuiltInsOnlyInLegacyMode()
    {
        const string formula = "'left' ?? 'right'";
        await Assert.That(new Expression(formula).Evaluate<string>()).IsEqualTo("left");
        Assert.Throws<NCalcParserException>(() => new Expression(formula, Legacy).Evaluate());

        await Assert.That(new Expression("isNullOrEmpty('')").Evaluate<bool>()).IsTrue();
        Assert.Throws<NCalcFunctionNotFoundException>(() => new Expression("isNullOrEmpty('')", Legacy).Evaluate());
        await Assert.That(BuiltInFunctionHelper.GetBuiltInFunctionNames(preserveLegacyScorbBehavior: true))
            .DoesNotContain("isNullOrEmpty");
    }

    [Test]
    [Arguments("Abs([m])", 2.5)]
    [Arguments("Ceiling([m])", 3d)]
    [Arguments("Floor([m])", 2d)]
    [Arguments("Truncate([m])", 2d)]
    [Arguments("Round([m], 0)", 2d)]
    [Arguments("Pow([m], 2)", 6.25)]
    [Arguments("[m] ** 2", 6.25)]
    public async Task ShouldKeepDoubleResultsForDecimalMathOnlyInLegacyMode(string formula, double expected)
    {
        var legacy = new Expression(formula, Legacy);
        var current = new Expression(formula);
        legacy.Parameters["m"] = current.Parameters["m"] = 2.5m;

        await Assert.That(legacy.Evaluate()).IsEqualTo((object)expected);
        await Assert.That(current.Evaluate()).IsEqualTo((object)(decimal)expected);
    }

    [Test]
    public async Task ShouldKeepLegacyPromotionOfEnumsAndWideIntegers()
    {
        var legacyEnum = new Expression("[day] * 2.5", Legacy);
        var currentEnum = new Expression("[day] * 2.5");
        legacyEnum.Parameters["day"] = currentEnum.Parameters["day"] = DayOfWeek.Tuesday;

        await Assert.That(legacyEnum.Evaluate()).IsEqualTo((object)5d);
        Assert.Throws<InvalidOperationException>(() => currentEnum.Evaluate());

        var legacyLong = new Expression("[l] * [f]", Legacy);
        var currentLong = new Expression("[l] * [f]");
        legacyLong.Parameters["l"] = currentLong.Parameters["l"] = 3L;
        legacyLong.Parameters["f"] = currentLong.Parameters["f"] = 2.5f;

        await Assert.That(legacyLong.Evaluate()).IsEqualTo((object)6L);
        await Assert.That(currentLong.Evaluate()).IsEqualTo((object)7.5f);
    }

    [Test]
    [Arguments("[name ]", "name ")]
    [Arguments("{ name }", " name ")]
    [Arguments("[ ]", " ")]
    public async Task ShouldKeepTheWhiteSpaceOfBracedIdentifiers(string formula, string parameter)
    {
        var expression = new Expression(formula);
        expression.Parameters[parameter] = 1;

        await Assert.That(expression.Evaluate()).IsEqualTo((object)1);
    }
}
