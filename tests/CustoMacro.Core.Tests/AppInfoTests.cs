using CustoMacro.Core;

namespace CustoMacro.Core.Tests;

public class AppInfoTests
{
    [Fact]
    public void Name_IsCustoMacro() => Assert.Equal("CustoMacro", AppInfo.Name);
}
