/*
 * 验证用牌请求和结果在不依赖 Unity 运行时的前提下，能够完整表达用牌事实。
 */
using System;
using System.Reflection;
using NUnit.Framework;

public sealed class CardUseContractsTests
{
    [Test]
    public void CardUseRequest_StoresStableCardIdAndDirection()
    {
        Type requestType = GetDomainType("CardUseRequest");
        Assert.That(requestType, Is.Not.Null);

        object request = Activator.CreateInstance(requestType, "attack", 1.5f, -2f);

        Assert.That(ReadProperty(request, "CardId"), Is.EqualTo("attack"));
        Assert.That(ReadProperty(request, "DirectionX"), Is.EqualTo(1.5f));
        Assert.That(ReadProperty(request, "DirectionY"), Is.EqualTo(-2f));
    }

    [Test]
    public void CardUseRequest_RejectsBlankCardId()
    {
        Type requestType = GetDomainType("CardUseRequest");
        Assert.That(requestType, Is.Not.Null);

        TargetInvocationException exception = Assert.Throws<TargetInvocationException>(() => Activator.CreateInstance(requestType, " ", 0f, 0f));

        Assert.That(exception.InnerException, Is.TypeOf<ArgumentException>());
    }

    [Test]
    public void CardUseResult_ReportsAcceptedAndRejectedRequests()
    {
        Type requestType = GetDomainType("CardUseRequest");
        Type resultType = GetDomainType("CardUseResult");
        Assert.That(requestType, Is.Not.Null);
        Assert.That(resultType, Is.Not.Null);
        object request = Activator.CreateInstance(requestType, "heal", 0f, 0f);

        object accepted = InvokeStatic(resultType, "Accepted", request);
        object rejected = InvokeStatic(resultType, "Rejected", request);

        Assert.That(ReadProperty(accepted, "Request"), Is.EqualTo(request));
        Assert.That(ReadProperty(accepted, "IsAccepted"), Is.EqualTo(true));
        Assert.That(ReadProperty(rejected, "Request"), Is.EqualTo(request));
        Assert.That(ReadProperty(rejected, "IsAccepted"), Is.EqualTo(false));
    }

    private static Type GetDomainType(string typeName)
    {
        return Type.GetType($"LastPosition.Domain.Cards.{typeName}, LastPosition.Domain");
    }

    private static object ReadProperty(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName);
        Assert.That(property, Is.Not.Null, $"缺少属性 {propertyName}");
        return property.GetValue(target);
    }

    private static object InvokeStatic(Type type, string methodName, object argument)
    {
        MethodInfo method = type.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static);
        Assert.That(method, Is.Not.Null, $"缺少静态方法 {methodName}");
        return method.Invoke(null, new[] { argument });
    }
}
