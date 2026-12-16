using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class HeavyCompute : MonoBehaviour
{
    public async void HeavyMethod()
    {
        await Task.Run(SuperHeavyMethod);
        Debug.Log("Finish");
    }

    async void SuperHeavyMethod()
    {
        await Task.Delay(5000);
    }
}
