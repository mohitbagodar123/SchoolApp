# Vidyalaya (विद्यालय) — Complete Product Walkthrough Script (English & Hinglish)

> **Purpose**: Production-ready, short-beat AI voiceover script (English & Hinglish) and synchronized browser walkthrough guide for **Vidyalaya**, covering **School Admin / Principal**, **Teacher**, and **Parent / Guardian** personas.  
> **Seeded Demo Accounts** (from `DemoDataSeeder`):
> - **Principal / School Admin**: `principal@dpsbokaro.com` / `Vidyalaya@2026`
> - **Teacher (Class 10-A)**: `sunita.sharma@dpsbokaro.com` / `Teacher@2026`
> - **Parent (Aarav Sharma, Class 10-A)**: Mobile `9876543210` (Mobile + PIN login)

---

## 1. Opening – The Problem
- **Route**: `/login`
- **Screen / Browser Cues**:
  1. Start on the Vidyalaya Login Screen (`/login`).
  2. Click the **English / हिन्दी** toggle chip in the top-right corner of the card to demonstrate instant bilingual support.
  3. Briefly show the two login tabs: **Parent Login** (Mobile + PIN) and **Staff Login** (Email + Password).

**[VO - HI]**
> हर सुबह... भारत के हज़ारों स्कूलों में एक जैसी तस्वीर दिखाई देती है।
>
> कहीं टीचर्स पेपर रजिस्टर में अटेंडेंस भर रहे हैं...
>
> कहीं प्रिंसिपल ज़रूरी सर्कुलर ढूंढ रहे हैं...
>
> कहीं पेरेंट्स स्कूल में फोन करके पूछ रहे हैं कि आज होमवर्क क्या मिला...
>
> और कहीं एग्ज़ाम के रिज़ल्ट तैयार करने के लिए टीचर्स Excel Sheets में घंटों बिता रहे हैं।
>
> स्कूल चलाने में इतनी मेहनत लगनी ही नहीं चाहिए।
>
> क्योंकि टीचर्स का समय पढ़ाने के लिए है, पेपरवर्क के लिए नहीं।
>
> पेरेंट्स का समय अपने बच्चों के लिए है, बार-बार स्कूल में फोन करने के लिए नहीं।
>
> और प्रिंसिपल का काम हर छोटी चीज़ को मैनेज करना नहीं, बल्कि पूरे स्कूल को बेहतर बनाना है।
>
> इसी सोच के साथ बनाया गया है विद्यालय।
>
> एक मॉडर्न, Offline-First और Bilingual School Operating System, जो खास तौर पर भारतीय K-12 स्कूलों के लिए बनाया गया है।
>
> चाहे आप प्रिंसिपल हों, टीचर हों या पेरेंट... विद्यालय सभी को एक ही प्लेटफॉर्म पर जोड़ता है।
>
> और सबसे खास बात... इंटरनेट न होने पर भी आपके ज़रूरी स्कूल वर्कफ़्लो चलते रहते हैं।
>
> आइए देखते हैं कैसे।

**[VO - EN]**
> Every morning... thousands of schools across India see the exact same picture.
>
> Somewhere, teachers are filling out paper attendance registers...
>
> Somewhere, a Principal is searching for an urgent circular...
>
> Somewhere, parents are calling the school office just to ask what homework was assigned today...
>
> And somewhere, teachers are spending hours trapped in Excel sheets just to prepare exam results.
>
> Running a school should never be this hard.
>
> Because a teacher's time is meant for teaching, not paperwork.
>
> A parent's time is meant for their child, not repeated phone calls to the office.
>
> And a Principal's job is not to micromanage every small task, but to lead the entire school forward.
>
> That is why we built Vidyalaya.
>
> A modern, Offline-First, Bilingual School Operating System designed specifically for Indian K-12 schools.
>
> Whether you are a Principal, a Teacher, or a Parent... Vidyalaya connects everyone on a single platform.
>
> And best of all... your essential school workflows keep running even when the internet goes down.
>
> Let's see how.

---

## 2. Principal & School Administration Experience
- **Persona**: `SchoolAdmin` (`principal@dpsbokaro.com` / `Vidyalaya@2026`)
- **Routes**: `/dashboard` → `/students` → `/admin/import` → `/staff-board` → `/timetable` → `/calendar` → `/master-data` → `/marks/approval` → `/admit-cards` → `/fees` → `/payroll` → `/compose` → `/session-closeout`
- **Screen / Browser Cues**:
  1. Log in under **Staff Login** with `principal@dpsbokaro.com` / `Vidyalaya@2026`.
  2. On `/dashboard`, show **Attendance Compliance**, the **11:00 AM cut-off** highlight, and the **CBSE Attendance Tracker**.
  3. Press `Ctrl+K` to open **Omni-Search**, type `"Aarav"`, and jump to the student profile.
  4. Open **CSV Import Wizard** (`/admin/import`) to show file upload & dry-run validation.
  5. Step through **Staff Board** (`/staff-board`), **Timetable** (`/timetable`), **Calendar** (`/calendar`), and **Master Data** (`/master-data`).
  6. Step through **Approvals** (`/marks/approval`), **Admit Cards** (`/admit-cards`), **Fees** (`/fees`), and **Payroll** (`/payroll`).
  7. Open **Compose** (`/compose`) for Official Circulars with read tracking, briefly show **Session Closeout** (`/session-closeout`), then **Sign Out**.

**[VO - HI]**
> सबसे पहले बात करते हैं स्कूल के लीडर यानी प्रिंसिपल की।
>
> जैसे ही प्रिंसिपल विद्यालय में लॉगिन करते हैं, उनके सामने खुलता है एक पूरा School Command Center।
>
> Executive Dashboard पर एक ही नज़र में पूरे स्कूल की Attendance Compliance दिखाई देती है।
>
> किस क्लास ने अटेंडेंस सबमिट कर दी है और किसकी अभी बाकी है... सब कुछ तुरंत पता चल जाता है।
>
> अगर किसी क्लास ने सुबह 11 बजे तक अटेंडेंस सबमिट नहीं की, तो सिस्टम उसे तुरंत हाईलाइट कर देता है।
>
> इसके साथ ही CBSE Attendance Tracker की मदद से प्रिंसिपल उन स्टूडेंट्स की पहचान महीनों पहले कर सकते हैं जिनकी अटेंडेंस लागू बोर्ड आवश्यकताओं से कम होने की आशंका है।
>
> अब आखिरी समय में कोई सरप्राइज़ नहीं।
>
> किसी भी स्टूडेंट, पेरेंट या स्टाफ मेंबर की जानकारी चाहिए?
>
> बस Control K दबाइए, Omni-Search खोलिए और नाम टाइप करते ही सीधे उनकी प्रोफाइल पर पहुंच जाइए।
>
> और अगर आप पुराने रजिस्टर या Excel Sheets से विद्यालय पर शिफ्ट हो रहे हैं, तो CSV Import Wizard इस काम को बेहद आसान बना देता है।
>
> अपनी डेटा फाइल अपलोड कीजिए... सिस्टम गलत मोबाइल नंबर और डुप्लीकेट एंट्री जैसी समस्याओं को पहचानने में मदद करता है।
>
> यानि पुराने डेटा को नए सिस्टम में लाना अब मुश्किल नहीं।
>
> स्कूल के रोज़ाना के ऑपरेशन्स को मैनेज करना भी उतना ही आसान है।
>
> Staff Board पर प्रिंसिपल देख सकते हैं कि आज कौन-कौन से टीचर्स चेक-इन कर चुके हैं।
>
> Timetable और School Calendar से क्लास शेड्यूल, एग्ज़ाम डेट्स और छुट्टियां एक ही जगह मैनेज होती हैं।
>
> और Master Data की मदद से एडमिन खुद Classes, Sections, Subjects और Academic Years को आसानी से मैनेज कर सकते हैं।
>
> अब बात करते हैं Academics और Finance की।
>
> टीचर्स जब Marks Enter करते हैं, तो वे सीधे पेरेंट्स को दिखाई नहीं देते।
>
> पहले प्रिंसिपल Marks Approval में उन्हें रिव्यू करते हैं और फिर एक क्लिक में Results Publish कर सकते हैं।
>
> इसी सिस्टम से Admit Cards और Student ID Cards भी तैयार किए जा सकते हैं।
>
> Fees Management में हर स्टूडेंट की फीस, बकाया राशि और पेमेंट रिसीट्स का पूरा रिकॉर्ड मिलता है।
>
> और Payroll के ज़रिए स्टाफ की Monthly Salary और Salary Slips भी एक ही जगह मैनेज होती हैं।
>
> अब स्कूल कम्युनिकेशन की बात करते हैं।
>
> Official Circular Composer की मदद से प्रिंसिपल पूरे स्कूल या किसी खास क्लास को ज़रूरी नोटिस, छुट्टियों की जानकारी या PTM अपडेट भेज सकते हैं।
>
> और सबसे अच्छी बात... वे यह भी देख सकते हैं कि कितने पेरेंट्स ने सर्कुलर पढ़ लिया है।
>
> Academic Year खत्म होने पर Session Closeout की मदद से स्टूडेंट्स को अगली क्लास में प्रमोट करना भी आसान हो जाता है।
>
> और हर ज़रूरी बदलाव का Audit Record सुरक्षित रहता है।
>
> यानि स्कूल लीडरशिप के लिए बेहतर Visibility, बेहतर Control और कम Administrative Hassle।

**[VO - EN]**
> Let's start with the leader of the school—the Principal.
>
> The moment the Principal logs into Vidyalaya, a complete School Command Center opens up.
>
> Right on the Executive Dashboard, school-wide Attendance Compliance is visible at a glance.
>
> Which classes have submitted attendance, and which ones are still pending... everything is clear immediately.
>
> If any class misses the 11:00 AM cut-off, the system highlights it right away.
>
> And with the CBSE Attendance Tracker, Principals can identify students at risk of falling below applicable board requirements months in advance.
>
> No more last-minute surprises.
>
> Need details on any student, parent, or staff member?
>
> Just press Control K to open Omni-Search, type a name, and jump straight to their profile.
>
> And if you are migrating from paper registers or Excel sheets, the CSV Import Wizard makes onboarding effortless.
>
> Simply upload your data file... and the system helps catch issues like invalid mobile numbers or duplicate entries before importing.
>
> Bringing your existing school data into a modern system is no longer a headache.
>
> Managing daily campus operations is just as smooth.
>
> On the Staff Board, the Principal can see which teachers have checked in for the day.
>
> Timetable and School Calendar keep class schedules, exam dates, and holidays organized in one place.
>
> And with Master Data, admins can easily manage Classes, Sections, Subjects, and Academic Years on their own.
>
> Now let's look at Academics and Finance.
>
> When teachers enter marks, they are never shown to parents right away.
>
> First, the Principal reviews them in Marks Approval, and then publishes Results with a single click.
>
> Admit Cards and Student ID Cards can also be generated right from the same system.
>
> In Fees Management, you get a complete record of every student's fees, pending dues, and payment receipts.
>
> And through Payroll, monthly staff salaries and salary slips are managed in the exact same place.
>
> Now let's talk about school communication.
>
> With the Official Circular Composer, the Principal can send important notices, holiday updates, or PTM reminders to the entire school or specific classes.
>
> And best of all... they can see exactly how many parents have read the circular.
>
> At the end of the Academic Year, Session Closeout makes promoting students to the next grade simple and clean.
>
> And every sensitive change is protected by an Audit Record.
>
> Better visibility, stronger control, and far less administrative hassle for school leadership.

---

## 3. Teacher Experience – More Time for Teaching
- **Persona**: `Teacher` (`sunita.sharma@dpsbokaro.com` / `Teacher@2026`)
- **Routes**: `/teacher` → `/staff-attendance` → `/attendance` → `/attendance/history` → `/marks/entry` → `/homework` → `/leave` → `/timetable` → `/inbox`
- **Screen / Browser Cues**:
  1. Log in under **Staff Login** with `sunita.sharma@dpsbokaro.com` / `Teacher@2026`.
  2. On `/teacher`, show **My Classes**, **Timetable**, and pending tasks.
  3. Open **My Check-In** (`/staff-attendance`) and tap to check in.
  4. Open **Attendance** (`/attendance`) for Class 10-A. Show all students default to **Present**.
  5. Tap 2 students (`Present → Absent → Late`) and click **Submit**.
  6. Tap a student's name to open **30-Day Attendance History** (`/attendance/history`) and show the direct **Call Guardian** action.
  7. Point out the **Offline Sync** indicator in the top bar.
  8. Open **Marks** (`/marks/entry`) and enter marks to show validation, percentage, and **CBSE 9-Point Grading**.
  9. Briefly show **Homework** (`/homework`), **Leave** (`/leave`), **Timetable** (`/timetable`), and **Inbox** (`/inbox`), then **Sign Out**.

**[VO - HI]**
> लेकिन किसी भी स्कूल सॉफ्टवेयर की असली सफलता इस बात से तय होती है कि टीचर्स के लिए उसका इस्तेमाल कितना आसान है।
>
> चलिए मिलते हैं सुनीता मैम से।
>
> सुबह स्कूल पहुंचते ही जब सुनीता मैम विद्यालय खोलती हैं, तो उन्हें सिर्फ वही दिखाई देता है जो उनके काम का है।
>
> उनकी Classes, उनका Timetable और आज के Pending Tasks।
>
> My Check-In पर बस एक टैप... और उनकी खुद की Attendance मार्क हो जाती है।
>
> अब देखते हैं कि वे अपनी 40 बच्चों की क्लास की Attendance कैसे लेती हैं।
>
> पहले जहां हर बच्चे का नाम पुकारकर अटेंडेंस मार्क करनी पड़ती थी, वहीं अब सभी बच्चे डिफॉल्ट रूप से Present होते हैं।
>
> सुनीता मैम को बस उन बच्चों पर टैप करना है जो Absent या Late हैं।
>
> एक टैप से Absent... दो टैप से Late... और फिर Submit।
>
> पूरी क्लास की Attendance 90 सेकंड से भी कम समय में पूरी की जा सकती है।
>
> ना लंबी रोल कॉल, ना पेपर रजिस्टर।
>
> अगर किसी बच्चे की लगातार छुट्टियों के बारे में जानना हो, तो उसके नाम पर टैप करते ही पिछले 30 दिनों की Attendance History और कुल Attendance Percentage दिखाई देता है।
>
> ज़रूरत पड़ने पर पेरेंट को सीधे कॉल भी किया जा सकता है।
>
> और सबसे खास बात...
>
> अगर क्लासरूम में इंटरनेट बंद हो जाए, तब भी सुनीता मैम का काम नहीं रुकता।
>
> Attendance फोन में सुरक्षित सेव रहती है और इंटरनेट वापस आते ही अपने आप Sync हो जाती है।
>
> अब बात करते हैं Exams की।
>
> पहले रिज़ल्ट तैयार करने के लिए देर रात तक Calculators और Excel Sheets में मेहनत करनी पड़ती थी।
>
> लेकिन विद्यालय की Marks Entry स्क्रीन पर टीचर्स को बस मार्क्स एंटर करने हैं।
>
> सिस्टम निर्धारित Marks Range को Validate करता है, Percentage Calculate करता है और कॉन्फ़िगर किए गए CBSE 9-Point Grading System के अनुसार Grade तय करता है।
>
> इसके अलावा सुनीता मैम कुछ ही सेकंड में Daily Homework पोस्ट कर सकती हैं, Leave Requests देख सकती हैं, अपना Timetable चेक कर सकती हैं और Inbox में स्कूल के Official Circulars पढ़ सकती हैं।
>
> और यह सब... बिना अपना Personal WhatsApp Number शेयर किए।
>
> विद्यालय का मकसद साफ है।
>
> टीचर्स का Administrative Work कम करना, ताकि वे अपना ज़्यादा समय बच्चों को पढ़ाने में लगा सकें।

**[VO - EN]**
> True success for any school software comes down to one thing: how easy is it for teachers to use?
>
> Let's meet Sunita Ma'am.
>
> When Sunita Ma'am opens Vidyalaya in the morning, she sees only what matters to her.
>
> Her Classes, her Timetable, and today's Pending Tasks.
>
> Just one tap on My Check-In... and her own attendance is marked.
>
> Now watch how she takes attendance for a class of forty students.
>
> Instead of calling out forty names one by one, every student defaults to Present.
>
> Sunita Ma'am only taps the students who are Absent or Late.
>
> One tap for Absent... two taps for Late... and Submit.
>
> The entire class attendance can be completed in under ninety seconds.
>
> No long roll calls, no paper registers.
>
> Want to check why a student has been missing school? Tap their name to view their 30-day Attendance History and cumulative Attendance Percentage.
>
> And if needed, she can call the parent directly.
>
> Best of all...
>
> Even if the classroom loses internet connectivity, Sunita Ma'am's work never stops.
>
> Attendance is saved safely on the device and syncs automatically the moment internet returns.
>
> Now let's talk about Exams.
>
> Preparing results used to mean late nights with calculators and Excel sheets.
>
> On Vidyalaya's Marks Entry screen, teachers simply enter the marks.
>
> The system validates the configured Marks Range, calculates the Percentage, and assigns the Grade according to the configured CBSE 9-Point Grading System.
>
> Sunita Ma'am can also post Daily Homework in seconds, review Leave Requests, check her Timetable, and read Official Circulars in her Inbox.
>
> And all of this... without ever sharing her personal WhatsApp number.
>
> Vidyalaya's mission is simple.
>
> Reduce administrative work for teachers, so they can spend more time teaching.

---

## 4. Parent Experience – Complete Peace of Mind
- **Persona**: `Parent` (Mobile `9876543210` + PIN)
- **Routes**: `/parent` → `/inbox` → `/homework` → `/calendar` → `/parent/report-card` → `/fees` → `/leave` → `/settings`
- **Screen / Browser Cues**:
  1. On `/login`, stay on the **Parent Login** tab. Enter `9876543210` and PIN, then sign in.
  2. On `/parent` (**My Child Dashboard**), highlight the **Sibling Switcher**, live attendance status, and summary cards.
  3. Open **Inbox** (`/inbox`) for Official Circulars and attendance alerts, plus **Homework** (`/homework`) and **Calendar** (`/calendar`).
  4. Open **Report Card** (`/parent/report-card`) to preview and download the bilingual PDF Report Card.
  5. Open **Fees** (`/fees`) for fee history and payment receipts, and **Leave** (`/leave`) for 1-tap leave application.
  6. Open **Settings** (`/settings`) and toggle **English / हिन्दी** to show the full app in Hindi (and where parents can change their PIN).

**[VO - HI]**
> अब बात करते हैं स्कूल के सबसे महत्वपूर्ण पार्टनर की... पेरेंट्स की।
>
> क्योंकि हर पेरेंट के मन में कुछ सवाल होते हैं।
>
> आज मेरा बच्चा स्कूल पहुंचा या नहीं?
>
> आज उसे क्या Homework मिला?
>
> उसका Result कैसा रहा?
>
> और क्या स्कूल की कोई ज़रूरी सूचना आई है?
>
> विद्यालय इन सभी सवालों का जवाब देता है... एक ही ऐप में।
>
> पेरेंट्स को किसी मुश्किल Username या लंबे Password की ज़रूरत नहीं है।
>
> वे अपने Registered Mobile Number और आसान PIN से लॉगिन कर सकते हैं... और जब चाहें, Settings से अपना PIN बदल भी सकते हैं।
>
> और अगर एक ही परिवार के दो बच्चे अलग-अलग क्लास में पढ़ते हैं, तो Sibling Switcher की मदद से दोनों की प्रोफाइल एक ही ऐप में देखी जा सकती हैं।
>
> My Child Dashboard पर पेरेंट्स को अपने बच्चे की ज़रूरी जानकारी एक ही जगह मिलती है।
>
> जैसे ही टीचर बच्चे को Absent मार्क करते हैं, पेरेंट्स को Attendance Notification मिल सकता है।
>
> और अगर इंटरनेट उपलब्ध न हो, तो कॉन्फ़िगर किए गए SMS Alert के ज़रिए भी सूचना भेजी जा सकती है।
>
> पेरेंट्स आज का Homework, School Calendar और सभी Official Circulars सीधे अपने Inbox में देख सकते हैं।
>
> एग्ज़ाम के रिज़ल्ट पब्लिश होने पर लंबी लाइनों में लगने की ज़रूरत नहीं।
>
> पेरेंट्स अपने फोन पर बच्चे का Official PDF Report Card देख और डाउनलोड कर सकते हैं।
>
> यह रिपोर्ट कार्ड हिंदी और इंग्लिश दोनों में तैयार किया जा सकता है, जिससे इसे समझना और प्रिंट करना आसान हो जाता है।
>
> इसके अलावा वे अपनी Fees History और Payment Receipts देख सकते हैं।
>
> कागज़ पर Leave Application लिखने के बजाय कुछ ही सेकंड में Leave Apply कर सकते हैं।
>
> और Settings में जाकर पूरे ऐप को अपनी पसंद की भाषा यानी हिंदी या इंग्लिश में इस्तेमाल कर सकते हैं।
>
> अब स्कूल से जुड़ी हर ज़रूरी जानकारी... बस एक टैप दूर।

**[VO - EN]**
> Now let's talk about the school's most important partner... Parents.
>
> Because every parent has the same daily questions on their mind.
>
> Did my child reach school safely today?
>
> What Homework was assigned?
>
> How did they perform in their Results?
>
> And did the school send any important notice?
>
> Vidyalaya answers every one of these questions... in a single app.
>
> Parents don't need complicated usernames or long passwords.
>
> They log in with their Registered Mobile Number and a simple PIN... and can change their PIN anytime from Settings.
>
> And if two siblings study in different grades, the Sibling Switcher lets parents view both children's profiles inside the same app.
>
> On the My Child Dashboard, parents get everything they need in one place.
>
> As soon as a teacher marks a student Absent, parents can receive an Attendance Notification.
>
> And if internet is unavailable, a configured SMS Alert can deliver the update.
>
> Parents can check today's Homework, the School Calendar, and all Official Circulars right in their Inbox.
>
> When exam results are published, there is no need to stand in long queues.
>
> Parents can view and download their child's Official PDF Report Card right on their phone.
>
> The report card can be generated in both Hindi and English, making it easy to read and print.
>
> They can also check their Fees History and Payment Receipts.
>
> Instead of writing paper leave notes, they can apply for Leave in just seconds.
>
> And in Settings, they can switch the entire app to their preferred language—Hindi or English.
>
> Every important update from school... is now just one tap away.

---

## 5. Closing – The Vidyalaya Promise
- **Route**: `/dashboard` or `/login`
- **Screen / Browser Cues**:
  1. End on a clean view of the Executive Dashboard or the Vidyalaya Login branding card.

**[VO - HI]**
> तो यह है विद्यालय।
>
> एक ऐसा प्लेटफॉर्म जो स्कूल के तीनों महत्वपूर्ण हिस्सों को एक साथ जोड़ता है।
>
> प्रिंसिपल को देता है पूरे स्कूल पर बेहतर Visibility और Control।
>
> टीचर्स को देता है Paperwork से आज़ादी और पढ़ाने के लिए ज़्यादा समय।
>
> और पेरेंट्स को देता है अपने बच्चों की पढ़ाई और स्कूल से जुड़ी हर ज़रूरी जानकारी का भरोसा।
>
> एक ही प्लेटफॉर्म।
>
> दो भाषाएं।
>
> Offline-First अनुभव।
>
> और स्कूल के हर व्यक्ति के लिए एक आसान डिजिटल सिस्टम।
>
> क्योंकि एक बेहतर स्कूल सिर्फ अच्छी बिल्डिंग या स्मार्ट क्लासरूम से नहीं बनता।
>
> एक बेहतर स्कूल बनता है बेहतर मैनेजमेंट से, सशक्त टीचर्स से, सुरक्षित स्टूडेंट्स से और भरोसेमंद पेरेंट कम्युनिकेशन से।
>
> कम पेपरवर्क। कम उलझन। बेहतर कम्युनिकेशन। और पढ़ाने के लिए ज़्यादा समय।
>
> विद्यालय – स्कूल मैनेजमेंट का नया तरीका।
>
> अपने स्कूल को आज ही डिजिटल बनाइए।
>
> विद्यालय में आपका स्वागत है।

**[VO - EN]**
> This is Vidyalaya.
>
> A platform that brings all three pillars of a school together.
>
> Giving Principals better Visibility and Control across the entire school.
>
> Giving Teachers freedom from paperwork and more time to teach.
>
> And giving Parents complete confidence and clarity about their child's school life.
>
> One platform.
>
> Two languages.
>
> An Offline-First experience.
>
> And a simple digital system for everyone in your school.
>
> Because a great school isn't built by buildings or smart classrooms alone.
>
> A great school is built by strong management, empowered teachers, protected students, and trusted parent communication.
>
> Less paperwork. Less confusion. Better communication. And more time for teaching.
>
> Vidyalaya — the modern way to run a school.
>
> Take your school digital today.
>
> Welcome to Vidyalaya.

---

## Clean Copy-Paste TTS Blocks (For Direct AI Voiceover Generation)

### Full Hinglish Voiceover (Copy-Paste Ready)

```text
हर सुबह... भारत के हज़ारों स्कूलों में एक जैसी तस्वीर दिखाई देती है।
कहीं टीचर्स पेपर रजिस्टर में अटेंडेंस भर रहे हैं...
कहीं प्रिंसिपल ज़रूरी सर्कुलर ढूंढ रहे हैं...
कहीं पेरेंट्स स्कूल में फोन करके पूछ रहे हैं कि आज होमवर्क क्या मिला...
और कहीं एग्ज़ाम के रिज़ल्ट तैयार करने के लिए टीचर्स Excel Sheets में घंटों बिता रहे हैं।
स्कूल चलाने में इतनी मेहनत लगनी ही नहीं चाहिए।
क्योंकि टीचर्स का समय पढ़ाने के लिए है, पेपरवर्क के लिए नहीं।
पेरेंट्स का समय अपने बच्चों के लिए है, बार-बार स्कूल में फोन करने के लिए नहीं।
और प्रिंसिपल का काम हर छोटी चीज़ को मैनेज करना नहीं, बल्कि पूरे स्कूल को बेहतर बनाना है।
इसी सोच के साथ बनाया गया है विद्यालय।
एक मॉडर्न, Offline-First और Bilingual School Operating System, जो खास तौर पर भारतीय K-12 स्कूलों के लिए बनाया गया है।
चाहे आप प्रिंसिपल हों, टीचर हों या पेरेंट... विद्यालय सभी को एक ही प्लेटफॉर्म पर जोड़ता है।
और सबसे खास बात... इंटरनेट न होने पर भी आपके ज़रूरी स्कूल वर्कफ़्लो चलते रहते हैं।
आइए देखते हैं कैसे।

सबसे पहले बात करते हैं स्कूल के लीडर यानी प्रिंसिपल की।
जैसे ही प्रिंसिपल विद्यालय में लॉगिन करते हैं, उनके सामने खुलता है एक पूरा School Command Center।
Executive Dashboard पर एक ही नज़र में पूरे स्कूल की Attendance Compliance दिखाई देती है।
किस क्लास ने अटेंडेंस सबमिट कर दी है और किसकी अभी बाकी है... सब कुछ तुरंत पता चल जाता है।
अगर किसी क्लास ने सुबह 11 बजे तक अटेंडेंस सबमिट नहीं की, तो सिस्टम उसे तुरंत हाईलाइट कर देता है।
इसके साथ ही CBSE Attendance Tracker की मदद से प्रिंसिपल उन स्टूडेंट्स की पहचान महीनों पहले कर सकते हैं जिनकी अटेंडेंस लागू बोर्ड आवश्यकताओं से कम होने की आशंका है।
अब आखिरी समय में कोई सरप्राइज़ नहीं।
किसी भी स्टूडेंट, पेरेंट या स्टाफ मेंबर की जानकारी चाहिए?
बस Control K दबाइए, Omni-Search खोलिए और नाम टाइप करते ही सीधे उनकी प्रोफाइल पर पहुंच जाइए।
और अगर आप पुराने रजिस्टर या Excel Sheets से विद्यालय पर शिफ्ट हो रहे हैं, तो CSV Import Wizard इस काम को बेहद आसान बना देता है।
अपनी डेटा फाइल अपलोड कीजिए... सिस्टम गलत मोबाइल नंबर और डुप्लीकेट एंट्री जैसी समस्याओं को पहचानने में मदद करता है।
यानि पुराने डेटा को नए सिस्टम में लाना अब मुश्किल नहीं।
स्कूल के रोज़ाना के ऑपरेशन्स को मैनेज करना भी उतना ही आसान है।
Staff Board पर प्रिंसिपल देख सकते हैं कि आज कौन-कौन से टीचर्स चेक-इन कर चुके हैं।
Timetable और School Calendar से क्लास शेड्यूल, एग्ज़ाम डेट्स और छुट्टियां एक ही जगह मैनेज होती हैं।
और Master Data की मदद से एडमिन खुद Classes, Sections, Subjects और Academic Years को आसानी से मैनेज कर सकते हैं।
अब बात करते हैं Academics और Finance की।
टीचर्स जब Marks Enter करते हैं, तो वे सीधे पेरेंट्स को दिखाई नहीं देते।
पहले प्रिंसिपल Marks Approval में उन्हें रिव्यू करते हैं और फिर एक क्लिक में Results Publish कर सकते हैं।
इसी सिस्टम से Admit Cards और Student ID Cards भी तैयार किए जा सकते हैं।
Fees Management में हर स्टूडेंट की फीस, बकाया राशि और पेमेंट रिसीट्स का पूरा रिकॉर्ड मिलता है।
और Payroll के ज़रिए स्टाफ की Monthly Salary और Salary Slips भी एक ही जगह मैनेज होती हैं।
अब स्कूल कम्युनिकेशन की बात करते हैं।
Official Circular Composer की मदद से प्रिंसिपल पूरे स्कूल या किसी खास क्लास को ज़रूरी नोटिस, छुट्टियों की जानकारी या PTM अपडेट भेज सकते हैं।
और सबसे अच्छी बात... वे यह भी देख सकते हैं कि कितने पेरेंट्स ने सर्कुलर पढ़ लिया है।
Academic Year खत्म होने पर Session Closeout की मदद से स्टूडेंट्स को अगली क्लास में प्रमोट करना भी आसान हो जाता है।
और हर ज़रूरी बदलाव का Audit Record सुरक्षित रहता है।
यानि स्कूल लीडरशिप के लिए बेहतर Visibility, बेहतर Control और कम Administrative Hassle।

लेकिन किसी भी स्कूल सॉफ्टवेयर की असली सफलता इस बात से तय होती है कि टीचर्स के लिए उसका इस्तेमाल कितना आसान है।
चलिए मिलते हैं सुनीता मैम से।
सुबह स्कूल पहुंचते ही जब सुनीता मैम विद्यालय खोलती हैं, तो उन्हें सिर्फ वही दिखाई देता है जो उनके काम का है।
उनकी Classes, उनका Timetable और आज के Pending Tasks।
My Check-In पर बस एक टैप... और उनकी खुद की Attendance मार्क हो जाती है।
अब देखते हैं कि वे अपनी 40 बच्चों की क्लास की Attendance कैसे लेती हैं।
पहले जहां हर बच्चे का नाम पुकारकर अटेंडेंस मार्क करनी पड़ती थी, वहीं अब सभी बच्चे डिफॉल्ट रूप से Present होते हैं।
सुनीता मैम को बस उन बच्चों पर टैप करना है जो Absent या Late हैं।
एक टैप से Absent... दो टैप से Late... और फिर Submit।
पूरी क्लास की Attendance 90 सेकंड से भी कम समय में पूरी की जा सकती है।
ना लंबी रोल कॉल, ना पेपर रजिस्टर।
अगर किसी बच्चे की लगातार छुट्टियों के बारे में जानना हो, तो उसके नाम पर टैप करते ही पिछले 30 दिनों की Attendance History और कुल Attendance Percentage दिखाई देता है।
ज़रूरत पड़ने पर पेरेंट को सीधे कॉल भी किया जा सकता है।
और सबसे खास बात...
अगर क्लासरूम में इंटरनेट बंद हो जाए, तब भी सुनीता मैम का काम नहीं रुकता।
Attendance फोन में सुरक्षित सेव रहती है और इंटरनेट वापस आते ही अपने आप Sync हो जाती है।
अब बात करते हैं Exams की।
पहले रिज़ल्ट तैयार करने के लिए देर रात तक Calculators और Excel Sheets में मेहनत करनी पड़ती थी।
लेकिन विद्यालय की Marks Entry स्क्रीन पर टीचर्स को बस मार्क्स एंटर करने हैं।
सिस्टम निर्धारित Marks Range को Validate करता है, Percentage Calculate करता है और कॉन्फ़िगर किए गए CBSE 9-Point Grading System के अनुसार Grade तय करता है।
इसके अलावा सुनीता मैम कुछ ही सेकंड में Daily Homework पोस्ट कर सकती हैं, Leave Requests देख सकती हैं, अपना Timetable चेक कर सकती हैं और Inbox में स्कूल के Official Circulars पढ़ सकती हैं।
और यह सब... बिना अपना Personal WhatsApp Number शेयर किए।
विद्यालय का मकसद साफ है।
टीचर्स का Administrative Work कम करना, ताकि वे अपना ज़्यादा समय बच्चों को पढ़ाने में लगा सकें।

अब बात करते हैं स्कूल के सबसे महत्वपूर्ण पार्टनर की... पेरेंट्स की।
क्योंकि हर पेरेंट के मन में कुछ सवाल होते हैं।
आज मेरा बच्चा स्कूल पहुंचा या नहीं?
आज उसे क्या Homework मिला?
उसका Result कैसा रहा?
और क्या स्कूल की कोई ज़रूरी सूचना आई है?
विद्यालय इन सभी सवालों का जवाब देता है... एक ही ऐप में।
पेरेंट्स को किसी मुश्किल Username या लंबे Password की ज़रूरत नहीं है।
वे अपने Registered Mobile Number और आसान PIN से लॉगिन कर सकते हैं... और जब चाहें, Settings से अपना PIN बदल भी सकते हैं।
और अगर एक ही परिवार के दो बच्चे अलग-अलग क्लास में पढ़ते हैं, तो Sibling Switcher की मदद से दोनों की प्रोफाइल एक ही ऐप में देखी जा सकती हैं।
My Child Dashboard पर पेरेंट्स को अपने बच्चे की ज़रूरी जानकारी एक ही जगह मिलती है।
जैसे ही टीचर बच्चे को Absent मार्क करते हैं, पेरेंट्स को Attendance Notification मिल सकता है।
और अगर इंटरनेट उपलब्ध न हो, तो कॉन्फ़िगर किए गए SMS Alert के ज़रिए भी सूचना भेजी जा सकती है।
पेरेंट्स आज का Homework, School Calendar और सभी Official Circulars सीधे अपने Inbox में देख सकते हैं।
एग्ज़ाम के रिज़ल्ट पब्लिश होने पर लंबी लाइनों में लगने की ज़रूरत नहीं।
पेरेंट्स अपने फोन पर बच्चे का Official PDF Report Card देख और डाउनलोड कर सकते हैं।
यह रिपोर्ट कार्ड हिंदी और इंग्लिश दोनों में तैयार किया जा सकता है, जिससे इसे समझना और प्रिंट करना आसान हो जाता है।
इसके अलावा वे अपनी Fees History और Payment Receipts देख सकते हैं।
कागज़ पर Leave Application लिखने के बजाय कुछ ही सेकंड में Leave Apply कर सकते हैं।
और Settings में जाकर पूरे ऐप को अपनी पसंद की भाषा यानी हिंदी या इंग्लिश में इस्तेमाल कर सकते हैं।
अब स्कूल से जुड़ी हर ज़रूरी जानकारी... बस एक टैप दूर।

तो यह है विद्यालय।
एक ऐसा प्लेटफॉर्म जो स्कूल के तीनों महत्वपूर्ण हिस्सों को एक साथ जोड़ता है।
प्रिंसिपल को देता है पूरे स्कूल पर बेहतर Visibility और Control।
टीचर्स को देता है Paperwork से आज़ादी और पढ़ाने के लिए ज़्यादा समय।
और पेरेंट्स को देता है अपने बच्चों की पढ़ाई और स्कूल से जुड़ी हर ज़रूरी जानकारी का भरोसा।
एक ही प्लेटफॉर्म।
दो भाषाएं।
Offline-First अनुभव।
और स्कूल के हर व्यक्ति के लिए एक आसान डिजिटल सिस्टम।
क्योंकि एक बेहतर स्कूल सिर्फ अच्छी बिल्डिंग या स्मार्ट क्लासरूम से नहीं बनता।
एक बेहतर स्कूल बनता है बेहतर मैनेजमेंट से, सशक्त टीचर्स से, सुरक्षित स्टूडेंट्स से और भरोसेमंद पेरेंट कम्युनिकेशन से।
कम पेपरवर्क। कम उलझन। बेहतर कम्युनिकेशन। और पढ़ाने के लिए ज़्यादा समय।
विद्यालय – स्कूल मैनेजमेंट का नया तरीका।
अपने स्कूल को आज ही डिजिटल बनाइए।
विद्यालय में आपका स्वागत है।
```

---

### Full English Voiceover (Copy-Paste Ready)

```text
Every morning... thousands of schools across India see the exact same picture.
Somewhere, teachers are filling out paper attendance registers...
Somewhere, a Principal is searching for an urgent circular...
Somewhere, parents are calling the school office just to ask what homework was assigned today...
And somewhere, teachers are spending hours trapped in Excel sheets just to prepare exam results.
Running a school should never be this hard.
Because a teacher's time is meant for teaching, not paperwork.
A parent's time is meant for their child, not repeated phone calls to the office.
And a Principal's job is not to micromanage every small task, but to lead the entire school forward.
That is why we built Vidyalaya.
A modern, Offline-First, Bilingual School Operating System designed specifically for Indian K-12 schools.
Whether you are a Principal, a Teacher, or a Parent... Vidyalaya connects everyone on a single platform.
And best of all... your essential school workflows keep running even when the internet goes down.
Let's see how.

Let's start with the leader of the school—the Principal.
The moment the Principal logs into Vidyalaya, a complete School Command Center opens up.
Right on the Executive Dashboard, school-wide Attendance Compliance is visible at a glance.
Which classes have submitted attendance, and which ones are still pending... everything is clear immediately.
If any class misses the 11:00 AM cut-off, the system highlights it right away.
And with the CBSE Attendance Tracker, Principals can identify students at risk of falling below applicable board requirements months in advance.
No more last-minute surprises.
Need details on any student, parent, or staff member?
Just press Control K to open Omni-Search, type a name, and jump straight to their profile.
And if you are migrating from paper registers or Excel sheets, the CSV Import Wizard makes onboarding effortless.
Simply upload your data file... and the system helps catch issues like invalid mobile numbers or duplicate entries before importing.
Bringing your existing school data into a modern system is no longer a headache.
Managing daily campus operations is just as smooth.
On the Staff Board, the Principal can see which teachers have checked in for the day.
Timetable and School Calendar keep class schedules, exam dates, and holidays organized in one place.
And with Master Data, admins can easily manage Classes, Sections, Subjects, and Academic Years on their own.
Now let's look at Academics and Finance.
When teachers enter marks, they are never shown to parents right away.
First, the Principal reviews them in Marks Approval, and then publishes Results with a single click.
Admit Cards and Student ID Cards can also be generated right from the same system.
In Fees Management, you get a complete record of every student's fees, pending dues, and payment receipts.
And through Payroll, monthly staff salaries and salary slips are managed in the exact same place.
Now let's talk about school communication.
With the Official Circular Composer, the Principal can send important notices, holiday updates, or PTM reminders to the entire school or specific classes.
And best of all... they can see exactly how many parents have read the circular.
At the end of the Academic Year, Session Closeout makes promoting students to the next grade simple and clean.
And every sensitive change is protected by an Audit Record.
Better visibility, stronger control, and far less administrative hassle for school leadership.

True success for any school software comes down to one thing: how easy is it for teachers to use?
Let's meet Sunita Ma'am.
When Sunita Ma'am opens Vidyalaya in the morning, she sees only what matters to her.
Her Classes, her Timetable, and today's Pending Tasks.
Just one tap on My Check-In... and her own attendance is marked.
Now watch how she takes attendance for a class of forty students.
Instead of calling out forty names one by one, every student defaults to Present.
Sunita Ma'am only taps the students who are Absent or Late.
One tap for Absent... two taps for Late... and Submit.
The entire class attendance can be completed in under ninety seconds.
No long roll calls, no paper registers.
Want to check why a student has been missing school? Tap their name to view their 30-day Attendance History and cumulative Attendance Percentage.
And if needed, she can call the parent directly.
Best of all...
Even if the classroom loses internet connectivity, Sunita Ma'am's work never stops.
Attendance is saved safely on the device and syncs automatically the moment internet returns.
Now let's talk about Exams.
Preparing results used to mean late nights with calculators and Excel sheets.
On Vidyalaya's Marks Entry screen, teachers simply enter the marks.
The system validates the configured Marks Range, calculates the Percentage, and assigns the Grade according to the configured CBSE 9-Point Grading System.
Sunita Ma'am can also post Daily Homework in seconds, review Leave Requests, check her Timetable, and read Official Circulars in her Inbox.
And all of this... without ever sharing her personal WhatsApp number.
Vidyalaya's mission is simple.
Reduce administrative work for teachers, so they can spend more time teaching.

Now let's talk about the school's most important partner... Parents.
Because every parent has the same daily questions on their mind.
Did my child reach school safely today?
What Homework was assigned?
How did they perform in their Results?
And did the school send any important notice?
Vidyalaya answers every one of these questions... in a single app.
Parents don't need complicated usernames or long passwords.
They log in with their Registered Mobile Number and a simple PIN... and can change their PIN anytime from Settings.
And if two siblings study in different grades, the Sibling Switcher lets parents view both children's profiles inside the same app.
On the My Child Dashboard, parents get everything they need in one place.
As soon as a teacher marks a student Absent, parents can receive an Attendance Notification.
And if internet is unavailable, a configured SMS Alert can deliver the update.
Parents can check today's Homework, the School Calendar, and all Official Circulars right in their Inbox.
When exam results are published, there is no need to stand in long queues.
Parents can view and download their child's Official PDF Report Card right on their phone.
The report card can be generated in both Hindi and English, making it easy to read and print.
They can also check their Fees History and Payment Receipts.
Instead of writing paper leave notes, they can apply for Leave in just seconds.
And in Settings, they can switch the entire app to their preferred language—Hindi or English.
Every important update from school... is now just one tap away.

This is Vidyalaya.
A platform that brings all three pillars of a school together.
Giving Principals better Visibility and Control across the entire school.
Giving Teachers freedom from paperwork and more time to teach.
And giving Parents complete confidence and clarity about their child's school life.
One platform.
Two languages.
An Offline-First experience.
And a simple digital system for everyone in your school.
Because a great school isn't built by buildings or smart classrooms alone.
A great school is built by strong management, empowered teachers, protected students, and trusted parent communication.
Less paperwork. Less confusion. Better communication. And more time for teaching.
Vidyalaya — the modern way to run a school.
Take your school digital today.
Welcome to Vidyalaya.
```
