using System;
using System.Collections.Generic;

namespace GitAnalyzer.Models
{
    /// <summary>
    /// Результат ML-анализа выгорания по одному автору.
    /// </summary>
    public class BurnoutReport
    {
        public string Author { get; set; }
        public List<double> WeeklyStressLevels { get; set; }
        public List<string> WeekLabels { get; set; }
        public string Summary { get; set; }
        public double OverallScore { get; set; }

        public BurnoutReport()
        {
            WeeklyStressLevels = new List<double>();
            WeekLabels = new List<string>();
        }

        public BurnoutReport(string author)
        {
            Author = author;
            WeeklyStressLevels = new List<double>();
            WeekLabels = new List<string>();
            OverallScore = 0.0;
        }
    }
}