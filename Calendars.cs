// Each city's own calendar date, written in its country's language:
//   Iran        -> Persian (Solar Hijri) in Persian       پنجشنبه ۱۹ آذر ۱۴۰۵
//   Afghanistan -> Persian calendar, Dari month names      پنجشنبه ۱۹ قوس ۱۴۰۵
//   Gulf states -> Hijri (Umm al-Qura) in Arabic           الخميس ١ رجب ١٤٤٨ هـ
//   Israel      -> Hebrew calendar in Hebrew
//   Thailand    -> Buddhist era in Thai
//   Others      -> Gregorian in the country's language     четвер, 10 грудня 2026 р.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace WorldClock
{
    static class LocalCalendar
    {
        static readonly HashSet<string> HijriCountries = new HashSet<string> { "SA", "AE", "KW", "QA", "BH", "OM", "YE" };
        static readonly HashSet<string> ArabicDigits = new HashSet<string> { "SA", "AE", "KW", "QA", "BH", "OM", "YE", "EG", "SD", "IQ", "SY", "JO", "LB", "PS" };

        static readonly string[] FaWeekdays = { "یکشنبه", "دوشنبه", "سه‌شنبه", "چهارشنبه", "پنجشنبه", "جمعه", "شنبه" };
        static readonly string[] FaMonths = { "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور", "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند" };
        static readonly string[] DariMonths = { "حمل", "ثور", "جوزا", "سرطان", "اسد", "سنبله", "میزان", "عقرب", "قوس", "جدی", "دلو", "حوت" };
        static readonly string[] ArWeekdays = { "الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت" };
        static readonly string[] HijriMonths = { "محرم", "صفر", "ربيع الأول", "ربيع الآخر", "جمادى الأولى", "جمادى الآخرة", "رجب", "شعبان", "رمضان", "شوال", "ذو القعدة", "ذو الحجة" };

        // main language/culture of a country
        static readonly Dictionary<string, string> CultureFor = new Dictionary<string, string>
        {
            {"US","en-US"},{"GB","en-GB"},{"IE","en-IE"},{"CA","en-CA"},{"AU","en-AU"},{"NZ","en-NZ"},{"ZA","en-ZA"},
            {"IN","hi-IN"},{"PK","ur-PK"},{"BD","bn-BD"},{"LK","si-LK"},{"NP","ne-NP"},
            {"UA","uk-UA"},{"RU","ru-RU"},{"BY","be-BY"},{"KZ","kk-KZ"},{"UZ","uz-Latn-UZ"},{"AZ","az-Latn-AZ"},
            {"GE","ka-GE"},{"AM","hy-AM"},{"TR","tr-TR"},{"CY","el-CY"},
            {"DE","de-DE"},{"AT","de-AT"},{"CH","de-CH"},{"FR","fr-FR"},{"BE","nl-BE"},{"NL","nl-NL"},{"LU","fr-LU"},
            {"ES","es-ES"},{"PT","pt-PT"},{"IT","it-IT"},{"GR","el-GR"},{"PL","pl-PL"},{"CZ","cs-CZ"},{"SK","sk-SK"},
            {"HU","hu-HU"},{"RO","ro-RO"},{"BG","bg-BG"},{"RS","sr-Cyrl-RS"},{"HR","hr-HR"},{"SI","sl-SI"},
            {"SE","sv-SE"},{"NO","nb-NO"},{"DK","da-DK"},{"FI","fi-FI"},{"EE","et-EE"},{"LV","lv-LV"},{"LT","lt-LT"},
            {"CN","zh-CN"},{"TW","zh-TW"},{"HK","zh-HK"},{"JP","ja-JP"},{"KR","ko-KR"},{"TH","th-TH"},{"VN","vi-VN"},
            {"ID","id-ID"},{"MY","ms-MY"},{"SG","en-SG"},{"PH","en-PH"},
            {"BR","pt-BR"},{"MX","es-MX"},{"AR","es-AR"},{"CL","es-CL"},{"CO","es-CO"},{"PE","es-PE"},
            {"IL","he-IL"},{"EG","ar-EG"},{"IQ","ar-IQ"},{"JO","ar-JO"},{"LB","ar-LB"},{"SY","ar-SY"},{"PS","ar-PS"},
            {"MA","ar-MA"},{"DZ","ar-DZ"},{"TN","ar-TN"},{"LY","ar-LY"},{"SD","ar-SD"},
            {"NG","en-NG"},{"KE","en-KE"},{"ET","am-ET"}
        };

        static readonly Dictionary<string, CultureInfo> cultureCache = new Dictionary<string, CultureInfo>();

        // longForm: with weekday and year (normal size); short: fits narrow layouts
        // Right-to-left dates start with an invisible RTL mark so digits stay in the right place
        // even when the line starts with a number (e.g. "۱۹ آذر ۱۴۰۵").
        public static string Format(DateTime t, string cc, bool longForm)
        {
            string s = FormatRaw(t, cc, longForm);
            foreach (char ch in s)
            {
                if (ch >= '\u0590' && ch <= '\u08FF') return "\u200F" + s;   // Hebrew / Arabic / Persian
                if (char.IsLetter(ch) && ch < '\u0590') break;
            }
            return s;
        }

        static string FormatRaw(DateTime t, string cc, bool longForm)
        {
            cc = (cc ?? "").ToUpperInvariant();
            try
            {
                if (cc == "IR" || cc == "AF") return Persian(t, cc == "AF" ? DariMonths : FaMonths, longForm);
                if (HijriCountries.Contains(cc)) return Hijri(t, longForm);
                CultureInfo ci = CultureOf(cc);
                if (cc == "IL")
                {
                    try
                    {
                        var he = (CultureInfo)ci.Clone();
                        he.DateTimeFormat.Calendar = new HebrewCalendar();
                        return t.ToString(longForm ? "D" : "M", he);
                    }
                    catch { }
                }
                string s = t.ToString(longForm ? "D" : "M", ci);
                if (!longForm && cc == "TH") s += " " + t.ToString("yyyy", ci);
                return ArabicDigits.Contains(cc) ? ToDigits(s, '٠') : s;
            }
            catch
            {
                return t.ToString(longForm ? "dddd, d MMMM yyyy" : "d MMMM", CultureInfo.InvariantCulture);
            }
        }

        static string Persian(DateTime t, string[] months, bool longForm)
        {
            var pc = new PersianCalendar();
            string s = pc.GetDayOfMonth(t) + " " + months[pc.GetMonth(t) - 1] + " " + pc.GetYear(t);
            if (longForm) s = FaWeekdays[(int)t.DayOfWeek] + " " + s;
            return ToDigits(s, '۰');
        }

        static string Hijri(DateTime t, bool longForm)
        {
            Calendar cal;
            try { var u = new UmAlQuraCalendar(); u.GetYear(t); cal = u; }
            catch { cal = new HijriCalendar(); }
            string s = cal.GetDayOfMonth(t) + " " + HijriMonths[cal.GetMonth(t) - 1] + " " + cal.GetYear(t) + " هـ";
            if (longForm) s = ArWeekdays[(int)t.DayOfWeek] + " " + s;
            return ToDigits(s, '٠');
        }

        static string ToDigits(string s, char zero)
        {
            var sb = new StringBuilder(s.Length);
            foreach (char ch in s) sb.Append(ch >= '0' && ch <= '9' ? (char)(zero + (ch - '0')) : ch);
            return sb.ToString();
        }

        static CultureInfo CultureOf(string cc)
        {
            CultureInfo ci;
            if (cultureCache.TryGetValue(cc, out ci)) return ci;
            ci = null;
            string name;
            if (CultureFor.TryGetValue(cc, out name))
            {
                try { ci = CultureInfo.GetCultureInfo(name); } catch { }
            }
            if (ci == null && cc.Length == 2)
            {
                foreach (CultureInfo c in CultureInfo.GetCultures(CultureTypes.SpecificCultures))
                {
                    try
                    {
                        if (new RegionInfo(c.Name).TwoLetterISORegionName == cc) { ci = c; break; }
                    }
                    catch { }
                }
            }
            if (ci == null) ci = CultureInfo.GetCultureInfo("en-US");
            ci = Gregorian(ci, cc == "TH");
            cultureCache[cc] = ci;
            return ci;
        }

        // make sure the culture formats with the Gregorian calendar (Thailand keeps its Buddhist era)
        static CultureInfo Gregorian(CultureInfo ci, bool keepNative)
        {
            if (keepNative || ci.Calendar is GregorianCalendar) return ci;
            var copy = (CultureInfo)ci.Clone();
            foreach (Calendar cal in ci.OptionalCalendars)
                if (cal is GregorianCalendar) { copy.DateTimeFormat.Calendar = cal; return copy; }
            return ci;
        }

        // ---------------------------------------------------- country detection
        static Dictionary<string, string> nameToCode;

        public static string CodeFromCountryName(string country)
        {
            if (string.IsNullOrEmpty(country)) return null;
            if (nameToCode == null)
            {
                var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (CultureInfo c in CultureInfo.GetCultures(CultureTypes.SpecificCultures))
                {
                    try
                    {
                        var r = new RegionInfo(c.Name);
                        if (r.TwoLetterISORegionName.Length != 2) continue;
                        d[r.EnglishName] = r.TwoLetterISORegionName;
                        d[r.DisplayName] = r.TwoLetterISORegionName;
                    }
                    catch { }
                }
                d["United Arab Emirates"] = "AE";
                d["United States"] = "US";
                d["United Kingdom"] = "GB";
                d["Iran"] = "IR";
                d["Russia"] = "RU";
                d["Turkey"] = "TR";
                d["Türkiye"] = "TR";
                d["South Korea"] = "KR";
                d["Vietnam"] = "VN";
                nameToCode = d;
            }
            string code;
            return nameToCode.TryGetValue(country.Trim(), out code) ? code : null;
        }
    }
}
