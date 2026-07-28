using KSP.UI.Screens.DebugToolbar.Screens.Cheats;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MothPluginLibrary
{
    public class ModuleTrimodalEngine : PartModule, IEngineStatus
    {
        [KSPField]
        public string firstEngineID = "FirstEngineID";
        [KSPField]
        public string secondEngineID = "SecondEngineID";
        [KSPField]
        public string thirdEngineID = "ThirdEngineID";

        [KSPField]
        public string firstEngineModeDisplayName = "firstModeName";
        [KSPField]
        public string secondEngineModeDisplayName = "secondModeName";
        [KSPField]
        public string thirdEngineModeDisplayName = "thirdModeName";

        [KSPField]
        public bool carryOverThrottle = true;

        [KSPField(guiActive = true, guiActiveEditor = true, guiName = "#autoLOC_6001894", isPersistant = true)]
        public string modeInGUI = "placeholderModeName";
        [KSPField]
        public string engineID = "TrimodalEngineID";

        private ModuleEnginesFX firstModuleEnginesFX;
        private ModuleEnginesFX secondModuleEnginesFX;
        private ModuleEnginesFX thirdModuleEnginesFX;
        private ModuleEnginesFX temporaryModuleEnginesFX;

        public ModuleEnginesFX activeModuleEnginesFX;

        [KSPField(isPersistant = true)]
        public bool runningFirstEngine = true;
        [KSPField(isPersistant = true)]
        public bool runningSecondEngine = false;
        [KSPField(isPersistant = true)]
        public bool runningThirdEngine = false;

        private bool loadFailure;

        [KSPAction("#autoLOC_6001300")]
        public void ToggleModeAction(KSPActionParam param) => this.ToggleModeButton();
        [KSPEvent(guiActive = true, guiActiveEditor = true, guiName = "#autoLOC_6001393")]
        public void ToggleModeButton()
        {
            if (this.runningFirstEngine)
            {
                this.ActivateSecondMode(HighLogic.LoadedSceneIsFlight);
            }
            else if (this.runningSecondEngine)
            {
                this.ActivateThirdMode(HighLogic.LoadedSceneIsFlight);
            }
            else if (this.runningThirdEngine)
            {
                this.ActivateFirstMode(HighLogic.LoadedSceneIsFlight);
            }
        }

        [KSPAction("#autoLOC_6001381")]
        public void ShutdownEngineAction(KSPActionParam param)
        {
            this.activeModuleEnginesFX.Shutdown();
        }

        [KSPAction("#autoLOC_6001382")]
        public void ActivateEngineAction()
        {
            this.activeModuleEnginesFX.Activate();
        }

        [KSPAction("#autoLOC_6001380")]
        public void ToggleEngineAction()
        {
            if (this.activeModuleEnginesFX.EngineIgnited)
            {
                this.activeModuleEnginesFX.Shutdown();
            }
            else
                this.activeModuleEnginesFX.Activate();
        }

        private void ActivateFirstMode() => this.ActivateFirstMode(false);

        private void ActivateFirstMode(bool fireEvents)
        {
            if (!this.loadFailure == true)
            {
                if (fireEvents)
                {
                    if (!this.firstModuleEnginesFX.EngineIgnited)
                    {
                        if (this.thirdModuleEnginesFX.EngineIgnited || this.secondModuleEnginesFX.EngineIgnited)
                        {
                            this.firstModuleEnginesFX.Activate();
                        }
                    }
                    if (this.carryOverThrottle)
                    {
                        if (this.thirdModuleEnginesFX.currentThrottle > this.secondModuleEnginesFX.currentThrottle)
                        {
                            this.firstModuleEnginesFX.currentThrottle = this.thirdModuleEnginesFX.currentThrottle;
                        }
                        else
                            this.firstModuleEnginesFX.currentThrottle = this.secondModuleEnginesFX.currentThrottle;
                    }

                    if (this.thirdModuleEnginesFX.EngineIgnited) { this.thirdModuleEnginesFX.Shutdown(); }
                    if (this.secondModuleEnginesFX.EngineIgnited) { this.secondModuleEnginesFX.Shutdown(); }
                }

                this.runningFirstEngine = true;
                this.runningSecondEngine = false;
                this.runningThirdEngine = false;

                this.firstModuleEnginesFX.manuallyOverridden = false;
                this.firstModuleEnginesFX.isEnabled = true;

                this.secondModuleEnginesFX.manuallyOverridden = true;
                this.secondModuleEnginesFX.isEnabled = false;

                this.thirdModuleEnginesFX.manuallyOverridden = true;
                this.thirdModuleEnginesFX.isEnabled = false;

                this.activeModuleEnginesFX = firstModuleEnginesFX;
                this.setModeDisplayName();
                //GameEvents.onMultiModeEngineSwitchActive.Fire(this); //idk what this does its just in multimodeengine
                //this.reCalcDeltaV();
            }
        }

        private void ActivateSecondMode() => this.ActivateSecondMode(false);

        private void ActivateSecondMode(bool fireEvents)
        {
            if (!this.loadFailure == true)
            {
                if (fireEvents)
                {
                    if (!this.secondModuleEnginesFX.EngineIgnited)
                    {
                        if (this.firstModuleEnginesFX.EngineIgnited || this.thirdModuleEnginesFX.EngineIgnited)
                        {
                            this.secondModuleEnginesFX.Activate();
                        }
                    }
                    if (this.carryOverThrottle)
                    {
                        if (this.firstModuleEnginesFX.currentThrottle > this.thirdModuleEnginesFX.currentThrottle)
                        {
                            this.secondModuleEnginesFX.currentThrottle = this.firstModuleEnginesFX.currentThrottle;
                        }
                        else
                            this.secondModuleEnginesFX.currentThrottle = this.thirdModuleEnginesFX.currentThrottle;
                    }

                    if (this.firstModuleEnginesFX.EngineIgnited) { this.firstModuleEnginesFX.Shutdown(); }
                    if (this.thirdModuleEnginesFX.EngineIgnited) { this.thirdModuleEnginesFX.Shutdown(); }
                }

                this.runningFirstEngine = false;
                this.runningSecondEngine = true;
                this.runningThirdEngine = false;

                this.firstModuleEnginesFX.manuallyOverridden = true;
                this.firstModuleEnginesFX.isEnabled = false;

                this.secondModuleEnginesFX.manuallyOverridden = false;
                this.secondModuleEnginesFX.isEnabled = true;

                this.thirdModuleEnginesFX.manuallyOverridden = true;
                this.thirdModuleEnginesFX.isEnabled = false;

                this.activeModuleEnginesFX = secondModuleEnginesFX;
                this.setModeDisplayName();
                //GameEvents.onMultiModeEngineSwitchActive.Fire(this); //idk what this does its just in multimodeengine
                //this.reCalcDeltaV();
            }
        }

        private void ActivateThirdMode() => this.ActivateThirdMode(false);

        private void ActivateThirdMode(bool fireEvents)
        {
            if (!this.loadFailure == true)
            {
                if (fireEvents)
                {
                    if (!this.thirdModuleEnginesFX.EngineIgnited)
                    {
                        if (this.secondModuleEnginesFX.EngineIgnited || this.firstModuleEnginesFX.EngineIgnited)
                        {
                            this.thirdModuleEnginesFX.Activate();
                        }
                    }
                    if (this.carryOverThrottle)
                    {
                        if (this.secondModuleEnginesFX.currentThrottle > this.firstModuleEnginesFX.currentThrottle)
                        {
                            this.thirdModuleEnginesFX.currentThrottle = this.secondModuleEnginesFX.currentThrottle;
                        }
                        else
                            this.thirdModuleEnginesFX.currentThrottle = this.firstModuleEnginesFX.currentThrottle;
                    }

                    if (this.secondModuleEnginesFX.EngineIgnited) { this.secondModuleEnginesFX.Shutdown(); }
                    if (this.firstModuleEnginesFX.EngineIgnited) { this.firstModuleEnginesFX.Shutdown(); }
                }

                this.runningFirstEngine = false;
                this.runningSecondEngine = false;
                this.runningThirdEngine = true;

                this.firstModuleEnginesFX.manuallyOverridden = true;
                this.firstModuleEnginesFX.isEnabled = false;

                this.secondModuleEnginesFX.manuallyOverridden = true;
                this.secondModuleEnginesFX.isEnabled = false;

                this.thirdModuleEnginesFX.manuallyOverridden = false;
                this.thirdModuleEnginesFX.isEnabled = true;

                this.activeModuleEnginesFX = thirdModuleEnginesFX;
                this.setModeDisplayName();
                //GameEvents.onMultiModeEngineSwitchActive.Fire(this); //idk what this does its just in multimodeengine
                //this.reCalcDeltaV();
            }
        }

        private void reCalcDeltaV()
        {
            /*
            VesselDeltaV vesselDeltaV = this.vessel.VesselDeltaV;
            DeltaVEngineInfo dvEngineInfo = new DeltaVEngineInfo(vesselDeltaV, this.getCurrentEngine(), null);

            dvEngineInfo.propellantInfo.Clear();
            for (int index = 0; index < dvEngineInfo.engine.propellants.Count; ++index)
            {
                dvEngineInfo.propellantInfo.Add(new DeltaVPropellantInfo(dvEngineInfo.engine.propellants[index]));
            }

            dvEngineInfo.CalculateISP();
            dvEngineInfo.CalculateThrustVector();

            vesselDeltaV.engineStageSet.AddEngineWorkingSet(dvEngineInfo);

            this.vessel.VesselDeltaV.SetCalcsDirty(true, true);
            */
        }

        private ModuleEnginesFX getCurrentEngine()
        {
            return activeModuleEnginesFX;
        }

        private void setModeDisplayName()
        {
            string str = modeInGUI;
            if (this.runningFirstEngine)
            {
                if (!string.IsNullOrEmpty(this.firstEngineModeDisplayName))
                {
                    str = this.firstEngineModeDisplayName;
                }
                else
                    str = "FirstMode";
            }
            else if (this.runningSecondEngine)
            {
                if (!string.IsNullOrEmpty(this.secondEngineModeDisplayName))
                {
                    str = this.secondEngineModeDisplayName;
                }
                else
                    str = "SecondMode";
            }
            else if (this.runningThirdEngine)
            {
                if (!string.IsNullOrEmpty(this.thirdEngineModeDisplayName))
                {
                    str = this.thirdEngineModeDisplayName;
                }
                else
                    str = "ThirdMode";
            }
            this.modeInGUI = str;
        }

        public void onVesselModified(Vessel vessel)
        {
            if (!((UnityEngine.Object)vessel == (UnityEngine.Object)this.vessel))
                return;
        }

        public override void OnAwake()
        {
            GameEvents.onVesselWasModified.Add(new EventData<Vessel>.OnEvent(this.onVesselModified));
        }

        public void onDestroy()
        {
            GameEvents.onVesselWasModified.Remove(new EventData<Vessel>.OnEvent(this.onVesselModified));
        }

        public override void OnStart(StartState state)
        {
            this.setModeDisplayName();

            int moduleIndex = 0;
            for (int count = this.part.Modules.Count; moduleIndex < count; ++moduleIndex)
            {
                PartModule currentModule = this.part.Modules[moduleIndex];
                if (currentModule is ModuleEnginesFX)
                {
                    this.temporaryModuleEnginesFX = (ModuleEnginesFX) currentModule;
                    if (this.temporaryModuleEnginesFX.engineID == this.firstEngineID)
                    {
                        for (int action = 0; action < this.temporaryModuleEnginesFX.Actions.Count; action++)
                        {
                            this.temporaryModuleEnginesFX.Actions[action].active = false;
                        }

                        this.firstModuleEnginesFX = this.temporaryModuleEnginesFX;
                        continue;
                    }
                    else if (this.temporaryModuleEnginesFX.engineID == this.secondEngineID)
                    {
                        for (int action = 0; action < this.temporaryModuleEnginesFX.Actions.Count; action++)
                        {
                            this.temporaryModuleEnginesFX.Actions[action].active = false;
                        }

                        this.secondModuleEnginesFX = this.temporaryModuleEnginesFX;
                        continue;
                    }
                    else if (this.temporaryModuleEnginesFX.engineID == this.thirdEngineID)
                    {
                        for (int action = 0; action < this.temporaryModuleEnginesFX.Actions.Count; action++)
                        {
                            this.temporaryModuleEnginesFX.Actions[action].active = false;
                        }

                        this.thirdModuleEnginesFX = this.temporaryModuleEnginesFX;
                        continue;
                    }
                    else
                        continue;
                }
            }
            this.temporaryModuleEnginesFX = (ModuleEnginesFX) null;
            if ((UnityEngine.Object) this.firstModuleEnginesFX != (UnityEngine.Object) null)
            {
                if ((UnityEngine.Object) this.secondModuleEnginesFX != (UnityEngine.Object) null)
                {
                    if ((UnityEngine.Object)this.thirdModuleEnginesFX != (UnityEngine.Object)null)
                    {
                        if (this.runningFirstEngine)
                        {
                            this.ActivateFirstMode();
                        }
                        else if (this.runningSecondEngine)
                        {
                            this.ActivateSecondMode();
                        }
                        else if (this.runningThirdEngine)
                        {
                            this.ActivateThirdMode();
                        }
                        this.loadFailure = false;
                    }
                    else
                    {
                        Debug.LogError((object)"Failed to find third engine, check engine IDs and module definitions");
                        this.loadFailure = true;
                    }
                }
                else
                {
                    Debug.LogError((object)"Failed to find second engine, check engine IDs and module definitions");
                    this.loadFailure = true;
                }
            }
            else
            {
                Debug.LogError((object)"Failed to find first engine, check engine IDs and module definitions");
                this.loadFailure = true;
            }
        }

        public override void OnUpdate()
        {
            if (!this.loadFailure == true)
            {
                //implement autoswitch based on flameout (could allow for trimodal jet engines)
            }
        }

        public bool isOperational
        {
            get
            {
                return activeModuleEnginesFX.isOperational;
            }
        }

        public float normalizedOutput
        {
            get
            {
                return activeModuleEnginesFX.normalizedOutput;
            }
        }

        public float throttleSetting
        {
            get
            {
                return activeModuleEnginesFX.throttleSetting;
            }
        }

        public string engineName => this.engineID;
    }
}