using System;
using System.Linq;
using NUnit.Framework;

public class DeviceQualityTests
{
    static Type Service => AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LabSorting.Player.LabDeviceQuality")).First(t=>t!=null);
    [TestCase(true,2048,2048,8,45,"","","Low")]
    [TestCase(true,8192,512,8,45,"","","Low")]
    [TestCase(true,8192,4096,8,45,"Mali-G52","","Low")]
    [TestCase(true,4096,1024,8,45,"","","Medium")]
    [TestCase(true,8192,4096,8,45,"","","High")]
    [TestCase(true,0,0,0,0,null,null,"Medium")]
    [TestCase(true,8192,0,8,45,"","","Medium")]
    [TestCase(false,0,0,0,0,null,null,"High")]
    public void StartupRecommendation(bool mobile,int ram,int gpuMemory,int cores,int shader,string gpu,string cpu,string expected)
    {
        Assert.That(Service.GetMethod("Detect").Invoke(null,new object[]{mobile,ram,gpuMemory,cores,shader,gpu,cpu}).ToString(),Is.EqualTo(expected));
    }
    [TestCase(-1,"Auto")][TestCase(99,"Auto")][TestCase(0,"Auto")][TestCase(1,"Low")][TestCase(2,"Medium")][TestCase(3,"High")]
    public void SavedPreferenceValidation(int saved,string expected)
    {
        Assert.That(Service.GetMethod("ReadChoice").Invoke(null,new object[]{saved}).ToString(),Is.EqualTo(expected));
    }
}
