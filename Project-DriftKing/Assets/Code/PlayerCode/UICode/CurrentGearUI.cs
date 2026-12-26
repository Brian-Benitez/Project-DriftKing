using TMPro;
using UnityEngine;

public class CurrentGearUI : MonoBehaviour
{
    public TextMeshProUGUI CurrentGearText;

    public UnityCarControllers UnityCarControllersRef;

    public void SetGearNumberUI()
    {
        if (UnityCarControllersRef.CurrentGear == 1)
            CurrentGearText.text = "1";
        else if(UnityCarControllersRef .CurrentGear == 2)
            CurrentGearText.text = "2";
        else if(UnityCarControllersRef.CurrentGear == 3)
            CurrentGearText.text = "3";
        else if(UnityCarControllersRef.CurrentGear == 4)
            CurrentGearText.text = "4";
        else if(UnityCarControllersRef.CurrentGear == 5)
            CurrentGearText.text = "5";
    }
}
