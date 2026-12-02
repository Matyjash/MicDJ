namespace MicDJ.Core;

public interface IDefaultInputs
{
    string Get(int role);
    void Set(string id, int role);
}
