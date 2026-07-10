using System;
using System.Windows.Forms;

namespace pA_Sensor.Model.PowerSupply
{
    public class PowerSupplyElement
    {
        private double _voltage;
        private double _duration;
        private double _rampspeed;

        #region Constructor
        /// <summary>
        /// Constructor
        /// </summary>
        public PowerSupplyElement ()
        {
        }
        public PowerSupplyElement (double voltage, double duration, double rampspeed)
        {
            _voltage = voltage;
            _duration = duration;
            _rampspeed = rampspeed;

        }
        #endregion
        #region Properties
        public double Voltage
        {
            get { return this._voltage; }

            set
            {
                try
                {
                    this._voltage = value;

                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.ToString());
                }
            }
        }

        public double Duration
        {
            get { return this._duration; }

            set
            {
                try
                {
                    this._duration = value;

                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.ToString());
                }
            }
        }
        public double Rampspeed
        {
            get { return this._rampspeed; }

            set
            {
                try
                {
                    this._rampspeed = value;

                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.ToString());
                }
            }
        }
        #endregion

    }
}
