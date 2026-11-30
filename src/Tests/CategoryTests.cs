using ChessMess.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ChessMess.Tests;

[TestClass]
public sealed class CategoryTests
{
    [TestMethod]
    public void FromAge_Sixteen_IsCategoryB() =>
        Assert.AreEqual(Category.B, CategoryExtensions.FromAge(16));

    [TestMethod]
    public void FromAge_Nineteen_Throws() =>
        Assert.ThrowsExactly<ArgumentException>(() => CategoryExtensions.FromAge(19));
}
