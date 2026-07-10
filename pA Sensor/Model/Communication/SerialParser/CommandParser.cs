using System;

namespace pA_Sensor.Model.Communication.SerialParser
{
    public static class CommandParser
    {
        public static string GetPGACommand (string mode, int gain)
        {
            string mode_short="";
            if (mode == "Unity Gain") mode_short = "uni";
            else if (mode == "Manual") mode_short = "man";
            else if (mode == "Auto") mode_short = "aut";

            string configString = fillStringToLength($"pga:{mode_short}:{gain}$",12); //write config string pga:mode:gain
            return configString;
        }



        //formats sampling frequency config string and sends through serial
        public static string GetSFCommand (int frequency)
        {
            string configString = fillStringToLength($"f:{frequency}$", 12); //write config string f:frequency
            return configString;
        }


        //formats ADC config string and sends through serial
        public static string GetADCCommand (int res, double osr)
        {
            string configString = fillStringToLength($"adc:{res}:{osr}$",12); //write config string adc:res:osr
            return configString;
        }

        internal static string GetSyncCommand()
        {
            return fillStringToLength("sync:$", 12); //write config string sync
        }

        //function to fill config string to specified length with '$'
        private static string fillStringToLength (string orig, int length)
        {
            string filledString = orig;

            while (filledString.Length < length)
            {
                filledString = filledString + "$";
            }

            return filledString;
        }
        //using $ as termination character
    }
}
