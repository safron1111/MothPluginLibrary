using CommNet.Network;
using KSP.Localization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

[assembly: AssemblyMetadata("HotReload", "true")]

namespace MothPluginLibrary
{
    public class ModuleConfigurableIspEngine : ModuleEnginesFX, IThrustProvider
    {
        [KSPField]
        public float defaultMaxSteps = 100f;

        [KSPField]
        public float minimumTargetIsp;
        [KSPField]
        public float maximumTargetIsp;
        private float defaultIspStepSize => (maximumTargetIsp - minimumTargetIsp) / defaultMaxSteps;

        private float maximumTargetThrust;
        private float maximumThrustPower => this.maximumTargetThrust * minimumTargetIsp;
        private float minimumTargetThrust => this.maximumThrustPower / this.maximumTargetIsp;

        private float defaultThrustStepSize => (maximumTargetThrust - minimumTargetThrust) / defaultMaxSteps;

        [KSPField]
        public bool vacuumBalance = true;

        [UI_FloatRange(minValue = 0, maxValue = 100, stepIncrement = 1, affectSymCounterparts = UI_Scene.All)]
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Isp Setting")]
        public float targetSlider;

        [KSPField(guiActive = true, guiActiveEditor = true, guiName = "Target Isp", guiUnits = "s", isPersistant = true)]
        public float targetIsp;
        [KSPField(guiActive = true, guiActiveEditor = true, guiName = "Target Thrust", guiUnits = " kN", isPersistant = true)]
        public float targetThrust;

        private FloatCurve originalAtmosphereCurve => new FloatCurve(this.atmosphereCurve.Curve.keys);
        private FloatCurve maxIspAtmosphereCurve => this.getTargetAtmosphereCurve(1);
        private FloatCurve minIspAtmosphereCurve => this.getTargetAtmosphereCurve(2);

        public override void OnAwake()
        {
            base.OnAwake();

            originalAtmosphereCurve.Curve = new AnimationCurve(this.atmosphereCurve.Curve.keys);
            if (this.maximumTargetThrust != this.maxThrust)
            {
                this.maximumTargetThrust = this.maxThrust;
            }

            targetIsp = minimumTargetIsp + targetSlider * defaultIspStepSize;
            targetThrust = maximumTargetThrust - targetSlider * defaultThrustStepSize;
        }

        public override void OnLoad(ConfigNode node)
        {
            base.OnLoad(node);
            if (this.maximumTargetThrust != this.maxThrust)
            {
                this.maximumTargetThrust = this.maxThrust;
            }
        }

        public override void OnStart(StartState state)
        {
            base.OnStart(state);

            this.setAtmosphereCurve(3);
            this.setThrust();

            BaseField field = Fields[nameof(targetSlider)];
            if (field != null)
            {
                field.OnValueModified += targetIspChanged;
            }
        }

        private void targetIspChanged(object obj)
        {
            this.targetIsp = minimumTargetIsp + targetSlider * defaultIspStepSize;
            this.targetThrust = maximumTargetThrust - targetSlider * defaultThrustStepSize;

            this.setAtmosphereCurve(3);
            this.setThrust();

            //Debug.Log((object)("maxIspFuelFlow: " + this.minimumTargetThrust / (this.maxIspAtmosphereCurve.Evaluate(0.0f) * this.g) + " minIspFuelFlow: " + this.maximumTargetThrust / (this.minIspAtmosphereCurve.Evaluate(0.0f) * this.g) + " maxFuelFlow: " + this.maxFuelFlow));
        }

        private void setThrust()
        {
            this.maxThrust = targetThrust;
            this.maxFuelFlow = this.maxThrust / (this.atmosphereCurve.Evaluate(0.0f) * this.g);
            //Debug.Log((object)("maxThrust: " + this.maxThrust + " maxFuelFlow: " + this.maxFuelFlow + " targetThrust: " + this.targetThrust));
        }

        private void setAtmosphereCurve(int mode) //mode: 1 = maxIsp, 2 = minIsp, 3 = targetIsp
        {
            FloatCurve newAtmosphereCurve = this.getTargetAtmosphereCurve(mode);
            this.atmosphereCurve = newAtmosphereCurve;
        }

        /*
        private FloatCurve getAtmosphereCurveImmutable(int mode) //mode: 1 = maxIsp, 2 = minIsp
        {
            if (mode == 1)
            {
                return this.maxIspAtmosphereCurve;
            } else if (mode == 2)
            {
                return this.minIspAtmosphereCurve;
            } else 
            {
                return this.originalAtmosphereCurve;
            }
        }
        */

        private FloatCurve getTargetAtmosphereCurve(int mode) //mode: 1 = maxIsp, 2 = minIsp, 3 = targetIsp
        {
            UnityEngine.Keyframe[] originalCurveKeys = this.originalAtmosphereCurve.Curve.keys;
            FloatCurve newAtmosphereCurve = new FloatCurve();
            float keyModifier = 1.0f;
            for (int keyIndex = 0; keyIndex < originalCurveKeys.Length; keyIndex++)
            {
                UnityEngine.Keyframe originalKey = originalCurveKeys[keyIndex];
                if (originalKey.time == 0)
                {
                    if (mode == 1)
                    {
                        keyModifier = this.maximumTargetIsp / originalKey.value;
                    } 
                    else if (mode == 2)
                    {
                        keyModifier = this.minimumTargetIsp / originalKey.value;
                    }
                    else if (mode == 3)
                    {
                        keyModifier = this.targetIsp / originalKey.value;
                    }    

                    float keyValue = originalKey.value * keyModifier;
                    newAtmosphereCurve.Add(originalKey.time, keyValue);
                    //Debug.Log((object)("keyIndex: " + keyIndex + ", keyModifier: " + keyModifier + ", keyValue: " + keyValue + ", originalKeyValue: " + originalKey.value));
                }
                else
                {
                    float keyValue = originalKey.value;
                    if (this.vacuumBalance == true)
                    {
                        keyValue = originalKey.value / (float)Math.Sqrt(1.25f * keyModifier);
                    }
                    else
                    {
                        keyValue = originalKey.value * keyModifier;
                    }
                    newAtmosphereCurve.Add(originalKey.time, keyValue);
                    //Debug.Log((object)("keyIndex: " + keyIndex + ", keyModifier: " + keyModifier + ", keyValue: " + keyValue + ", originalKeyValue: " + originalKey.value));
                }
            }
            return newAtmosphereCurve;
        }

        private string moduleTitle = "Configurable Isp Engine";
        public new string GetModuleTitle() => moduleTitle;
        public override string GetModuleDisplayName() => moduleTitle;

        protected override string GetInfoThrust(bool mainInfoWindow)
        {
            float originalMaxFlow = this.maxFuelFlow;
            string thrustInfo = "";

            FloatCurve maxIspCurve = this.maxIspAtmosphereCurve; //this.getAtmosphereCurveImmutable(1);
            FloatCurve minIspCurve = this.minIspAtmosphereCurve; //this.getAtmosphereCurveImmutable(2);
            //Debug.Log((object)("" + this.atmosphereCurve.Curve.keys.Length));

            this.maxFuelFlow = this.minimumTargetThrust / (maxIspCurve.Evaluate(0.0f) * this.g);
            float vacThrustinMaxIsp = this.GetEngineThrust(maxIspCurve.Evaluate(0f), 1f);
            float slThrustinMaxIsp = this.GetEngineThrust(maxIspCurve.Evaluate(1f), 1f);

            this.maxFuelFlow = this.maximumTargetThrust / (minIspCurve.Evaluate(0.0f) * this.g);
            float vacThrustinMinIsp = this.GetEngineThrust(minIspCurve.Evaluate(0f), 1f);
            float slThrustinMinIsp = this.GetEngineThrust(minIspCurve.Evaluate(1f), 1f);
            //Debug.Log((object)("vacThrustinMaxIsp " + vacThrustinMaxIsp + " vacThrustinMinIsp " + vacThrustinMinIsp + " slThrustinMaxIsp " + slThrustinMaxIsp + " slThrustinMinIsp " + slThrustinMinIsp));
            if (this.useThrottleIspCurve)
            {
                vacThrustinMaxIsp *= this.GetThrottlingMult(0.0f, 1f);
                vacThrustinMinIsp *= this.GetThrottlingMult(0.0f, 1f);
                slThrustinMaxIsp *= this.GetThrottlingMult(1f, 1f);
                slThrustinMinIsp *= this.GetThrottlingMult(1f, 1f);
            }

            string throttleLocked = "";
            if (this.throttleLocked)
            {
                throttleLocked = Localizer.Format("#autoLOC_6001000");
            }

            if (this.atmChangeFlow)
            {
                string machStrMaxIsp = "";
                string machStrMinIsp = "";
                string stationaryStrMaxIsp = "";
                string stationaryStrMinIsp = "";

                if (this.useVelCurve)
                {
                    float vMax;
                    float vMach;
                    this.velCurve.FindMinMaxValue(out float _, out vMax, out float _, out vMach);
                    if ((double)vMax > (double)this.flowMultCap)
                    {
                        float num = vMax - this.flowMultCap;
                        vMax = this.flowMultCap + num / (this.flowMultCapSharpness + num / this.flowMultCap);
                    }
                    machStrMaxIsp += Localizer.Format("#autoLOC_220691", (slThrustinMaxIsp * vMax).ToString("0.0##"), vMach.ToString("0.#"));
                    machStrMinIsp += Localizer.Format("#autoLOC_220691", (slThrustinMinIsp * vMax).ToString("0.0##"), vMach.ToString("0.#"));
                    stationaryStrMaxIsp += Localizer.Format("#autoLOC_220695", slThrustinMaxIsp.ToString("0.0##"));
                    stationaryStrMinIsp += Localizer.Format("#autoLOC_220695", slThrustinMinIsp.ToString("0.0##"));

                    thrustInfo = "Max Isp: " + machStrMaxIsp + stationaryStrMaxIsp + "\n" + "Min Isp: " + machStrMinIsp + stationaryStrMinIsp;
                }
            }
            else
            {
                this.maxFuelFlow = this.minimumTargetThrust / (maxIspCurve.Evaluate(0.0f) * this.g);
                float vacMinThrustinMaxIsp = this.GetEngineThrust(maxIspCurve.Evaluate(0f), 0f);
                float slMinThrustinMaxIsp = this.GetEngineThrust(maxIspCurve.Evaluate(1f), 0f);

                this.maxFuelFlow = this.maximumTargetThrust / (minIspCurve.Evaluate(0.0f) * this.g);
                float vacMinThrustinMinIsp = this.GetEngineThrust(minIspCurve.Evaluate(0f), 0f);
                float slMinThrustinMinIsp = this.GetEngineThrust(minIspCurve.Evaluate(1f), 0f);
                if (this.useThrottleIspCurve)
                {
                    vacMinThrustinMaxIsp *= this.GetThrottlingMult(0.0f, 0f);
                    vacMinThrustinMinIsp *= this.GetThrottlingMult(0.0f, 0f);
                    slMinThrustinMaxIsp *= this.GetThrottlingMult(1f, 0f);
                    slMinThrustinMinIsp *= this.GetThrottlingMult(1f, 0f);
                }

                string vacThrustMaxIspStr = "Thrust (Vac.): " + vacThrustinMaxIsp.ToString("0.###") + " kN";
                if (vacMinThrustinMaxIsp > 0.0f)
                    vacThrustMaxIspStr += "\n" + "Min. Thrust (Vac.): " + vacMinThrustinMaxIsp.ToString("0.###") + " kN";

                string vacThrustMinIspStr = "Thrust (Vac.): " + vacThrustinMinIsp.ToString("0.###") + " kN";
                if (vacMinThrustinMinIsp > 0.0f)
                    vacThrustMinIspStr += "\n" + "Min. Thrust (Vac.): " + vacMinThrustinMinIsp.ToString("0.###") + " kN";

                if (mainInfoWindow)
                {
                    string slThrustMaxIspStr = "Thrust (ASL): " + slThrustinMaxIsp.ToString("0.###") + " kN";
                    if (slMinThrustinMaxIsp > 0.0f)
                        slThrustMaxIspStr += "\n" + "Min. Thrust (ASL): " + slMinThrustinMaxIsp.ToString("0.###") + " kN";

                    string slThrustMinIspStr = "Thrust (ASL): " + slThrustinMinIsp.ToString("0.###") + " kN";
                    if (vacMinThrustinMinIsp > 0.0f)
                        slThrustMinIspStr += "\n" + "Min. Thrust (ASL): " + slMinThrustinMinIsp.ToString("0.###") + " kN";

                    thrustInfo = "<b>Minimum Isp Setting:</b> \n" + slThrustMinIspStr + "\n" + vacThrustMinIspStr + "\n" + "<b>Maximum Isp Setting:</b> \n" + slThrustMaxIspStr + "\n" + vacThrustMaxIspStr;
                }
                else
                {
                    thrustInfo = "Min Isp " + vacThrustMinIspStr + "\n" + "Max Isp " + vacThrustMaxIspStr;
                }
            }

            this.maxFuelFlow = originalMaxFlow;
            return thrustInfo;
        }

        public override string GetInfo()
        {
            /*
            //return base.GetInfo();
            string baseEngineInfo = this.GetInfoThrust(true) + Localizer.Format("#autoLOC_220745", this.atmosphereCurve.Evaluate(1f).ToString("0.###"), this.atmosphereCurve.Evaluate(0.0f).ToString("0.###")) + Localizer.Format("#autoLOC_220748");
            //#autoLOC_220745 = <b>Engine Isp: </b><<1>> (ASL) - <<2>> (Vac.)\n
            //#autoLOC_220748 = \n<b><color=#99ff00ff>Propellants:</color></b>\n
            int index = 0;
            for (int count = this.propellants.Count; index < count; ++index)
            {
                Propellant propellant = this.propellants[index];
                string propellantName = KSPUtil.PrintModuleName(propellant.displayName);
                baseEngineInfo = baseEngineInfo + Localizer.Format("#autoLOC_220756", propellantName, this.getMaxFuelFlow(propellant).ToString("0.0##")) + propellant.GetFlowModeDescription(); //#autoLOC_220756 = - <b><<1>></b>: <<2>>/sec. Max.\n
            }
            string info = baseEngineInfo + Localizer.Format("#autoLOC_220759", (this.ignitionThreshold * 100f).ToString("0.#")); //#autoLOC_220759 = <b>Engine stops under: </b><<1>>%\n
            if (!this.allowShutdown)
                info += Localizer.Format("#autoLOC_220761"); //#autoLOC_220761 = \n<b><color=orange>Engine cannot be shut down!</color></b>
            if (!this.allowRestart)
                info += Localizer.Format("#autoLOC_220762"); //#autoLOC_220762 = \n<b><color=orange>If shutdown, engine cannot restart.</color></b>
            return info;
            */

            string info = "";
            string infoThrust = this.GetInfoThrust(true);

            info += infoThrust + "\n";

            string minIsp = "<b>Minimum Isp Range:</b>\n" + this.minIspAtmosphereCurve.Evaluate(1f).ToString("0.###") + " (ASL) - " + this.minIspAtmosphereCurve.Evaluate(0f).ToString("0.###") + " (Vac.)";
            string maxIsp = "<b>Maximum Isp Range:</b>\n" + this.maxIspAtmosphereCurve.Evaluate(1f).ToString("0.###") + " (ASL) - " + this.maxIspAtmosphereCurve.Evaluate(0f).ToString("0.###") + " (Vac.)";

            info += "\n" + minIsp + "\n" + maxIsp;

            string propellantsStr = Localizer.Format("#autoLOC_220748");
            for (int i = 0; i < this.propellants.Count; ++i)
            {
                Propellant propellant = this.propellants[i];
                string propName = KSPUtil.PrintModuleName(propellant.displayName);

                string maxFlowMaxIsp = "Max Isp: " + (this.minimumTargetThrust / (this.maxIspAtmosphereCurve.Evaluate(0.0f) * this.g)).ToString("0.0##") + "/sec.";
                string maxFlowMinIsp = "Min Isp: " + (this.maximumTargetThrust / (this.minIspAtmosphereCurve.Evaluate(0.0f) * this.g)).ToString("0.0##") + "/sec.";

                string propellantInfoStr = " - <b>"+propName+":</b>\n" + maxFlowMaxIsp + "\n" + maxFlowMinIsp + "\n" + propellant.GetFlowModeDescription();

                propellantsStr += propellantInfoStr;
            }
            info += "\n" + propellantsStr;

            string ignitionThreshold = Localizer.Format("#autoLOC_220759", (this.ignitionThreshold * 100f).ToString("0.#"));
            info += ignitionThreshold;
            if (!this.allowShutdown)
                info += Localizer.Format("#autoLOC_220761");
            if (!this.allowRestart)
                info += Localizer.Format("#autoLOC_220762");

            return info;
        }
    }
}

