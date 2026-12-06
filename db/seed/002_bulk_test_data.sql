-- ============================================================================
-- Vidyalaya Comprehensive Bulk Test Data Seed Script
-- ============================================================================
-- Target Database : vidyalaya_dev
-- Target Tenant   : 01918342-1234-7000-8000-000000000001 (Delhi Public School)
-- Academic Year   : 01918342-1234-7000-8000-000000000002 (2026-2027)
--
-- Prerequisites:
--   1. Database schema initialized via POST /api/v1/dev/init-db
--   2. Safe to run with or without POST /api/v1/dev/seed-demo
--   3. Idempotent (uses ON CONFLICT DO NOTHING / WHERE NOT EXISTS)
--
-- Usage (PowerShell):
--   Get-Content db\seed\002_bulk_test_data.sql -Raw | docker exec -i vidyalaya-postgres psql -U school_owner -d vidyalaya_dev
-- ============================================================================

BEGIN;

-- Set tenant context for Row-Level Security (RLS)
SET LOCAL app.tenant_id = '01918342-1234-7000-8000-000000000001';

DO $$
DECLARE
    v_tenant_id     uuid := '01918342-1234-7000-8000-000000000001';
    v_acad_year_id  uuid := '01918342-1234-7000-8000-000000000002';
    v_term1_id      uuid := '01918342-1234-7000-8000-000000000081';
    v_term2_id      uuid := '01918342-1234-7000-8000-000000000082';
    v_admin_user_id uuid := '01918342-1234-7000-8000-000000000010';
    v_teacher1_uid  uuid := '01918342-1234-7000-8000-000000000020';
    v_parent1_uid   uuid := '01918342-1234-7000-8000-000000000030';
    v_now           timestamptz := now();
    v_today         date := CURRENT_DATE;
    v_pw_hash       text;

    -- Arrays for realistic Indian names
    v_first_male    text[] := ARRAY[
        'Aarav','Vivaan','Aditya','Vihaan','Arjun','Sai','Reyansh','Ayaan','Krishna','Ishaan',
        'Shaurya','Atharv','Advik','Pranav','Kabir','Dhruv','Ritvik','Anirudh','Rohan','Karan',
        'Dev','Yash','Harsh','Nikhil','Siddharth','Tanmay','Utkarsh','Varun','Manav','Gaurav',
        'Rishabh','Kunal','Samarth','Parth','Om','Lakshay','Kartik','Arnav','Darsh','Tejas',
        'Aryan','Shubham','Piyush','Abhinav','Mayank','Tushar','Naman','Chirag','Ansh','Surya'
    ];
    v_first_female  text[] := ARRAY[
        'Ananya','Diya','Saanvi','Aadhya','Kiara','Pari','Myra','Ira','Riya','Navya',
        'Prisha','Anvi','Aarohi','Meera','Kavya','Avni','Sara','Ishita','Tanvi','Nisha',
        'Priya','Sneha','Pooja','Neha','Shruti','Aditi','Kritika','Muskan','Palak','Simran',
        'Divya','Anjali','Swati','Manya','Roshni','Vanya','Tanya','Khushi','Sakshi','Nandini',
        'Bhavya','Charvi','Esha','Gauri','Harshita','Jhanvi','Komal','Lavanya','Mahika','Niharika'
    ];
    v_last_names    text[] := ARRAY[
        'Sharma','Verma','Patel','Singh','Kumar','Gupta','Joshi','Mishra','Pandey','Tiwari',
        'Yadav','Chauhan','Agarwal','Bansal','Mehta','Deshmukh','Kulkarni','Nair','Menon','Iyer',
        'Rao','Reddy','Das','Bose','Sen','Chatterjee','Mukherjee','Sinha','Thakur','Chopra'
    ];
    v_father_names  text[] := ARRAY[
        'Vikram','Rajesh','Suresh','Ramesh','Mahesh','Naresh','Dinesh','Mukesh','Sanjay','Vijay',
        'Ajay','Manoj','Ashok','Pradeep','Deepak','Alok','Pankaj','Rakesh','Vinod','Subhash',
        'Arvind','Anil','Sunil','Prakash','Hemant','Nitin','Vivek','Girish','Satish','Kishore'
    ];

    -- Class & Section IDs (5 classes x 2 sections = 10 sections)
    v_class_ids     uuid[] := ARRAY[
        '01918342-1234-7000-8000-000000000003'::uuid, -- Class 10 (existing DemoDataSeeder ID)
        '01918342-1234-7000-8000-000000000006'::uuid, -- Class 9  (existing DemoDataSeeder ID)
        '01918342-1234-7000-8000-000000000009'::uuid, -- Class 8
        '01918342-1234-7000-8000-00000000000c'::uuid, -- Class 7
        '01918342-1234-7000-8000-00000000000f'::uuid  -- Class 6
    ];
    v_class_names   text[] := ARRAY['Class 10','Class 9','Class 8','Class 7','Class 6'];
    v_class_orders  int[]  := ARRAY[10, 9, 8, 7, 6];

    v_sec_ids       uuid[] := ARRAY[
        '01918342-1234-7000-8000-000000000004'::uuid, -- 10-A (existing)
        '01918342-1234-7000-8000-000000000005'::uuid, -- 10-B (existing)
        '01918342-1234-7000-8000-000000000007'::uuid, -- 9-A  (existing)
        '01918342-1234-7000-8000-000000000008'::uuid, -- 9-B
        '01918342-1234-7000-8000-00000000000a'::uuid, -- 8-A
        '01918342-1234-7000-8000-00000000000b'::uuid, -- 8-B
        '01918342-1234-7000-8000-00000000000d'::uuid, -- 7-A
        '01918342-1234-7000-8000-00000000000e'::uuid, -- 7-B
        '01918342-1234-7000-8000-000000000011'::uuid, -- 6-A
        '01918342-1234-7000-8000-000000000012'::uuid  -- 6-B
    ];
    v_sec_class_idx int[]  := ARRAY[1, 1, 2, 2, 3, 3, 4, 4, 5, 5];
    v_sec_names     text[] := ARRAY['A','B','A','B','A','B','A','B','A','B'];
    v_sec_rooms     text[] := ARRAY[
        'Room 101','Room 102','Room 201','Room 202','Room 301',
        'Room 302','Room 401','Room 402','Room 501','Room 502'
    ];

    -- Subjects
    v_sub_ids       uuid[] := ARRAY[
        '01918342-1234-7000-8000-000000000101'::uuid, -- Mathematics
        '01918342-1234-7000-8000-000000000102'::uuid, -- Science
        '01918342-1234-7000-8000-000000000103'::uuid, -- English
        '01918342-1234-7000-8000-000000000104'::uuid, -- Hindi
        '01918342-1234-7000-8000-000000000105'::uuid, -- Social Science
        '01918342-1234-7000-8000-000000000106'::uuid, -- Computer Science
        '01918342-1234-7000-8000-000000000107'::uuid, -- Physical Education
        '01918342-1234-7000-8000-000000000108'::uuid  -- Sanskrit
    ];
    v_sub_names     text[] := ARRAY[
        'Mathematics','Science','English Language & Literature','Hindi Course-A',
        'Social Science','Computer Science','Physical Education','Sanskrit'
    ];
    v_sub_codes     text[] := ARRAY['041','086','184','002','087','083','048','122'];
    v_sub_elective  boolean[] := ARRAY[false,false,false,false,false,true,true,true];

    -- 20 Teachers data
    v_t_first       text[] := ARRAY[
        'Sunita','Rajesh','Anita','Suresh','Meenakshi','Prakash','Kavita','Ramesh','Deepika','Arvind',
        'Pooja','Manish','Swati','Vikram','Nandini','Alok','Shalini','Gaurav','Rekha','Sanjay'
    ];
    v_t_last        text[] := ARRAY[
        'Sharma','Kumar','Deshmukh','Tiwari','Iyer','Verma','Nair','Pandey','Joshi','Mishra',
        'Gupta','Chauhan','Agarwal','Singh','Rao','Bansal','Kulkarni','Mehta','Das','Sinha'
    ];
    v_t_roles       text[] := ARRAY[
        'Teacher','Teacher','Teacher','Teacher','Teacher','Teacher','Teacher','Teacher','Teacher','Teacher',
        'Teacher','Teacher','Teacher','Teacher','Teacher','Teacher','Teacher','SchoolAdmin','Accountant','Librarian'
    ];
    v_t_desig       text[] := ARRAY[
        'PGT Mathematics & Class Teacher','TGT Science','TGT English Literature','PGT Physics & Maths',
        'TGT Social Science','TGT Hindi','TGT Computer Science','PGT Chemistry','TGT English','PGT Mathematics',
        'TGT Science','TGT Hindi & Sanskrit','PRT General','TGT Social Science','PGT Biology','TGT Computer Science',
        'Physical Education Coach','Vice Principal','Senior Accountant','Head Librarian'
    ];

    -- Loop variables
    i               int;
    j               int;
    k               int;
    d               int;
    p               int;
    v_sid           uuid;
    v_uid           uuid;
    v_gid           uuid;
    v_enr_id        uuid;
    v_sec_idx       int;
    v_cls_idx       int;
    v_roll          int;
    v_gender        text;
    v_fn            text;
    v_ln            text;
    v_adm           text;
    v_dob           date;
    v_mobile        text;
    v_email         text;
    v_t_id          uuid;
    v_t_uid         uuid;
    v_t_name        text;
    v_sub_idx       int;
    v_slot_id       uuid;
    v_exam1_id      uuid := '01918342-1234-7000-8000-000000000201';
    v_exam2_id      uuid := '01918342-1234-7000-8000-000000000202';
    v_gscale_id     uuid := '01918342-1234-7000-8000-000000000250';
    v_es_id         uuid;
    v_ms_id         uuid;
    v_me_id         uuid;
    v_rc_id         uuid;
    v_marks         numeric(5,2);
    v_is_absent     boolean;
    v_sess_id       uuid;
    v_att_date      date;
    v_att_status    text;
    v_sync_seq      bigint;
    v_fs_id         uuid;
    v_inv_id        uuid;
    v_pay_id        uuid;
    v_tuition       numeric(10,2);
    v_net           numeric(10,2);
    v_paid          numeric(10,2);
    v_inv_status    text;
    v_inv_num       text;
    v_term_name     text;
    v_due_date      date;
    v_hw_id         uuid;
    v_leave_id      uuid;
    v_leave_cat     text;
    v_leave_stat    text;
    v_p_starts      text[] := ARRAY['08:30','09:15','10:15','11:00','12:30','01:15'];
    v_p_ends        text[] := ARRAY['09:15','10:00','11:00','11:45','01:15','02:00'];
    v_ms_status     text;
    v_total_marks   numeric(6,2);
    v_pct           numeric(5,2);
    v_grade         text;
BEGIN
    -- ========================================================================
    -- 0. ENSURE TENANT, ACADEMIC YEAR, TERMS, SETTINGS & ADMIN USER EXIST
    -- ========================================================================
    INSERT INTO tenancy.schools (
        "Id", "Name", "Code", "Board", "TimeZone", "Languages", "Status",
        "MaxStudents", "ContactEmail", "ContactMobile",
        "CreatedAt", "UpdatedAt"
    ) VALUES (
        v_tenant_id, 'Delhi Public School, Sector 4', 'DPS001', 'CBSE', 'Asia/Kolkata',
        ARRAY['en','hi'], 'Active', 5000, 'principal@dpsbokaro.com', '+919876540001',
        v_now, v_now
    ) ON CONFLICT ("Id") DO NOTHING;

    INSERT INTO tenancy.academic_years (
        "Id", "Name", "StartDate", "EndDate", "IsCurrent",
        "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
    ) VALUES (
        v_acad_year_id, '2026-2027', DATE '2026-04-01', DATE '2027-03-31', true,
        v_now, v_now, 0, v_tenant_id
    ) ON CONFLICT ("Id") DO NOTHING;

    INSERT INTO tenancy.academic_terms (
        "Id", "AcademicYearId", "Name", "StartDate", "EndDate",
        "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
    ) VALUES
        (v_term1_id, v_acad_year_id, 'Term 1 (Apr - Sep)', DATE '2026-04-01', DATE '2026-09-30', v_now, v_now, 0, v_tenant_id),
        (v_term2_id, v_acad_year_id, 'Term 2 (Oct - Mar)', DATE '2026-10-01', DATE '2027-03-31', v_now, v_now, 0, v_tenant_id)
    ON CONFLICT ("Id") DO NOTHING;

    INSERT INTO tenancy.school_settings (
        "Id", "AttendanceMode", "CutOffTime", "GradingScheme", "SupportedLanguages",
        "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
    ) VALUES (
        '01918342-1234-7000-8000-000000000083', 'Daily', INTERVAL '09:30:00', 'CBSE-9Point',
        ARRAY['en','hi'], v_now, v_now, 0, v_tenant_id
    ) ON CONFLICT ("TenantId") DO NOTHING;

    -- Grab existing teacher password hash (for Teacher@2026) so all 20 teacher accounts work with Teacher@2026
    SELECT "PasswordHash" INTO v_pw_hash
    FROM identity.users
    WHERE "Email" = 'sunita.sharma@dpsbokaro.com'
    LIMIT 1;

    -- ========================================================================
    -- 1. CLASSES & SECTIONS (Classes 6-10, Sections A & B = 10 Sections)
    -- ========================================================================
    FOR i IN 1..5 LOOP
        INSERT INTO tenancy.classes (
            "Id", "Name", "DisplayOrder", "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
        ) VALUES (
            v_class_ids[i], v_class_names[i], v_class_orders[i], v_now, v_now, 0, v_tenant_id
        ) ON CONFLICT ("Id") DO NOTHING;
    END LOOP;

    FOR i IN 1..10 LOOP
        INSERT INTO tenancy.sections (
            "Id", "ClassRoomId", "Name", "RoomNumber", "Capacity",
            "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
        ) VALUES (
            v_sec_ids[i], v_class_ids[v_sec_class_idx[i]], v_sec_names[i], v_sec_rooms[i], 40,
            v_now, v_now, 0, v_tenant_id
        ) ON CONFLICT ("Id") DO NOTHING;
    END LOOP;

    -- ========================================================================
    -- 2. SUBJECTS (8 Subjects)
    -- ========================================================================
    FOR i IN 1..8 LOOP
        INSERT INTO tenancy.subjects (
            "Id", "Name", "Code", "IsElective", "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
        ) VALUES (
            v_sub_ids[i], v_sub_names[i], v_sub_codes[i], v_sub_elective[i], v_now, v_now, 0, v_tenant_id
        ) ON CONFLICT ("Id") DO NOTHING;
    END LOOP;

    -- ========================================================================
    -- 3. 20 TEACHERS / STAFF + IDENTITY USERS + MEMBERSHIPS
    -- ========================================================================
    FOR i IN 1..20 LOOP
        v_t_id   := ('01918342-1234-7000-9100-' || lpad(to_hex(i), 12, '0'))::uuid;
        -- Preserve Sunita Sharma's DemoDataSeeder Staff/User IDs if i = 1
        IF i = 1 THEN
            v_t_id  := '01918342-1234-7000-8000-000000000060'::uuid;
            v_t_uid := v_teacher1_uid;
            v_email := 'sunita.sharma@dpsbokaro.com';
            v_mobile := '9876540002';
        ELSE
            v_t_uid := ('01918342-1234-7000-9200-' || lpad(to_hex(i), 12, '0'))::uuid;
            v_email := lower(v_t_first[i] || '.' || v_t_last[i] || '@dpsbokaro.com');
            v_mobile := '98765401' || lpad(i::text, 2, '0');
        END IF;

        INSERT INTO records.staff (
            "Id", "EmployeeCode", "FirstName", "LastName", "Email", "Mobile",
            "Role", "Designation", "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
        ) VALUES (
            v_t_id, 'EMP' || lpad(i::text, 3, '0'), v_t_first[i], v_t_last[i], v_email, v_mobile,
            v_t_roles[i], v_t_desig[i], v_now, v_now, 0, v_tenant_id
        ) ON CONFLICT ("TenantId", "EmployeeCode") DO NOTHING;

        -- Ensure user account exists (password = Teacher@2026 if v_pw_hash is populated)
        INSERT INTO identity.users (
            "Id", "Mobile", "Email", "PasswordHash", "IsSuperAdmin",
            "FailedLoginAttempts", "PermissionVersion", "CreatedAt", "UpdatedAt", "RowVersion"
        ) VALUES (
            v_t_uid, v_mobile, v_email, v_pw_hash, false, 0, 1, v_now, v_now, 0
        ) ON CONFLICT ("Mobile") DO NOTHING;

        -- Lookup actual user id in case it already existed
        SELECT "Id" INTO v_t_uid FROM identity.users WHERE "Email" = v_email LIMIT 1;
        SELECT "Id" INTO v_t_id FROM records.staff WHERE "TenantId" = v_tenant_id AND "EmployeeCode" = 'EMP' || lpad(i::text, 3, '0') LIMIT 1;

        INSERT INTO identity.memberships (
            "Id", "UserId", "TenantId", "Role", "Status", "StaffId",
            "CreatedAt", "UpdatedAt", "RowVersion"
        ) VALUES (
            ('01918342-1234-7000-9300-' || lpad(to_hex(i), 12, '0'))::uuid,
            v_t_uid, v_tenant_id, v_t_roles[i], 'Active', v_t_id,
            v_now, v_now, 0
        ) ON CONFLICT ("UserId", "TenantId") DO NOTHING;
    END LOOP;

    -- Teaching Assignments (Class Teachers for all 10 sections + subject teachers)
    FOR i IN 1..10 LOOP
        -- Teacher i is Class Teacher of Section i (teaches Subject ((i-1)%5)+1)
        SELECT "Id" INTO v_t_id FROM records.staff WHERE "TenantId" = v_tenant_id AND "EmployeeCode" = 'EMP' || lpad(i::text, 3, '0');
        SELECT "Id" INTO v_t_uid FROM identity.users WHERE "Email" = lower(v_t_first[i] || '.' || v_t_last[i] || '@dpsbokaro.com');
        v_sub_idx := ((i - 1) % 5) + 1;

        IF NOT EXISTS (
            SELECT 1 FROM records.teaching_assignments
            WHERE "TenantId" = v_tenant_id AND "StaffId" = v_t_id AND "SectionId" = v_sec_ids[i] AND "SubjectId" = v_sub_ids[v_sub_idx]
        ) THEN
            INSERT INTO records.teaching_assignments (
                "Id", "StaffId", "SectionId", "SubjectId", "IsClassTeacher",
                "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
            ) VALUES (
                ('01918342-1234-7000-9400-' || lpad(to_hex(i), 12, '0'))::uuid,
                v_t_id, v_sec_ids[i], v_sub_ids[v_sub_idx], true, v_now, v_now, 0, v_tenant_id
            );
        END IF;

        IF NOT EXISTS (
            SELECT 1 FROM dashboard.teacher_assignments
            WHERE "TenantId" = v_tenant_id AND "TeacherUserId" = v_t_uid AND "SectionId" = v_sec_ids[i]
        ) THEN
            INSERT INTO dashboard.teacher_assignments (
                "Id", "ClassRoomId", "SectionId", "SubjectId", "TeacherUserId", "IsClassTeacher",
                "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
            ) VALUES (
                ('01918342-1234-7000-9410-' || lpad(to_hex(i), 12, '0'))::uuid,
                v_class_ids[v_sec_class_idx[i]], v_sec_ids[i], v_sub_ids[v_sub_idx], v_t_uid, true,
                v_now, v_now, 0, v_tenant_id
            );
        END IF;

        -- Assign a second subject teacher (Teachers 11..17) to each section
        j := ((i - 1) % 7) + 11;
        v_sub_idx := ((i + 1) % 5) + 1;
        SELECT "Id" INTO v_t_id FROM records.staff WHERE "TenantId" = v_tenant_id AND "EmployeeCode" = 'EMP' || lpad(j::text, 3, '0');
        IF NOT EXISTS (
            SELECT 1 FROM records.teaching_assignments
            WHERE "TenantId" = v_tenant_id AND "StaffId" = v_t_id AND "SectionId" = v_sec_ids[i] AND "SubjectId" = v_sub_ids[v_sub_idx]
        ) THEN
            INSERT INTO records.teaching_assignments (
                "Id", "StaffId", "SectionId", "SubjectId", "IsClassTeacher",
                "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
            ) VALUES (
                ('01918342-1234-7000-9420-' || lpad(to_hex(i), 12, '0'))::uuid,
                v_t_id, v_sec_ids[i], v_sub_ids[v_sub_idx], false, v_now, v_now, 0, v_tenant_id
            );
        END IF;
    END LOOP;

    -- ========================================================================
    -- 4. 100 STUDENTS + ENROLLMENTS + GUARDIANS + LINKS
    --    10 sections x 10 students = 100 students (Student 1 = Aarav Sharma)
    -- ========================================================================
    FOR i IN 1..100 LOOP
        v_sec_idx := ((i - 1) / 10) + 1;
        v_cls_idx := v_sec_class_idx[v_sec_idx];
        v_roll    := ((i - 1) % 10) + 1;
        v_adm     := 'ADM-2026-' || lpad(i::text, 3, '0');

        IF i = 1 THEN
            v_sid    := '01918342-1234-7000-8000-000000000040'::uuid;
            v_gid    := '01918342-1234-7000-8000-000000000050'::uuid;
            v_fn     := 'Aarav';
            v_ln     := 'Sharma';
            v_gender := 'Male';
            v_dob    := DATE '2010-08-15';
            v_mobile := '9876543210';
        ELSE
            v_sid    := ('01918342-1234-7000-9500-' || lpad(to_hex(i), 12, '0'))::uuid;
            v_gid    := ('01918342-1234-7000-9600-' || lpad(to_hex(i), 12, '0'))::uuid;
            IF (i % 2) = 1 THEN
                v_gender := 'Male';
                v_fn     := v_first_male[((i / 2) % array_length(v_first_male, 1)) + 1];
            ELSE
                v_gender := 'Female';
                v_fn     := v_first_female[(((i - 1) / 2) % array_length(v_first_female, 1)) + 1];
            END IF;
            v_ln     := v_last_names[((i - 1) % array_length(v_last_names, 1)) + 1];
            -- Age appropriate to class: Class 10 ~2010, Class 9 ~2011, ..., Class 6 ~2014
            v_dob    := make_date(2009 + v_cls_idx, ((i - 1) % 12) + 1, ((i - 1) % 28) + 1);
            v_mobile := '987651' || lpad(i::text, 4, '0');
        END IF;

        INSERT INTO records.students (
            "Id", "AdmissionNumber", "FirstName", "LastName", "DateOfBirth", "Gender",
            "CurrentClassRoomId", "CurrentSectionId", "RollNumber", "Address",
            "IsActive", "CreatedAt", "UpdatedAt", "TenantId"
        ) VALUES (
            v_sid, v_adm, v_fn, v_ln, v_dob, v_gender,
            v_class_ids[v_cls_idx], v_sec_ids[v_sec_idx], v_roll::text,
            'Sector ' || ((i % 9) + 1)::text || ', Bokaro Steel City 82700' || ((i % 9) + 1)::text,
            true, v_now, v_now, v_tenant_id
        ) ON CONFLICT ("TenantId", "AdmissionNumber") DO NOTHING;

        -- Lookup actual student ID if already existed
        SELECT "Id" INTO v_sid FROM records.students WHERE "TenantId" = v_tenant_id AND "AdmissionNumber" = v_adm;

        -- Student Enrollment
        v_enr_id := ('01918342-1234-7000-9550-' || lpad(to_hex(i), 12, '0'))::uuid;
        IF NOT EXISTS (
            SELECT 1 FROM records.student_enrollments
            WHERE "TenantId" = v_tenant_id AND "StudentId" = v_sid AND "AcademicYearId" = v_acad_year_id
        ) THEN
            INSERT INTO records.student_enrollments (
                "Id", "StudentId", "AcademicYearId", "ClassRoomId", "SectionId",
                "RollNumber", "StartDate", "Status", "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
            ) VALUES (
                v_enr_id, v_sid, v_acad_year_id, v_class_ids[v_cls_idx], v_sec_ids[v_sec_idx],
                v_roll::text, DATE '2026-04-01', 'Active', v_now, v_now, 0, v_tenant_id
            );
        END IF;

        -- Guardian
        INSERT INTO records.guardians (
            "Id", "Mobile", "FirstName", "LastName", "Email", "Address",
            "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
        ) VALUES (
            v_gid, v_mobile,
            v_father_names[((i - 1) % array_length(v_father_names, 1)) + 1],
            v_ln,
            lower(v_father_names[((i - 1) % array_length(v_father_names, 1)) + 1] || '.' || v_ln || i::text || '@example.com'),
            'Sector ' || ((i % 9) + 1)::text || ', Bokaro Steel City 82700' || ((i % 9) + 1)::text,
            v_now, v_now, 0, v_tenant_id
        ) ON CONFLICT ("Id") DO NOTHING;

        IF NOT EXISTS (
            SELECT 1 FROM records.guardian_student_links
            WHERE "TenantId" = v_tenant_id AND "GuardianId" = v_gid AND "StudentId" = v_sid
        ) THEN
            INSERT INTO records.guardian_student_links (
                "Id", "GuardianId", "StudentId", "Relationship", "IsPrimaryContact", "CanPickUp",
                "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
            ) VALUES (
                ('01918342-1234-7000-9650-' || lpad(to_hex(i), 12, '0'))::uuid,
                v_gid, v_sid, 'Father', true, true, v_now, v_now, 0, v_tenant_id
            );
        END IF;
    END LOOP;

    -- Link a second child (ADM-2026-015) to demo parent 9876543210 so multi-child parent portal works out of the box
    SELECT "Id" INTO v_sid FROM records.students WHERE "TenantId" = v_tenant_id AND "AdmissionNumber" = 'ADM-2026-015';
    IF v_sid IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM records.guardian_student_links
        WHERE "TenantId" = v_tenant_id
          AND "GuardianId" = '01918342-1234-7000-8000-000000000050'::uuid
          AND "StudentId" = v_sid
    ) THEN
        INSERT INTO records.guardian_student_links (
            "Id", "GuardianId", "StudentId", "Relationship", "IsPrimaryContact", "CanPickUp",
            "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
        ) VALUES (
            '01918342-1234-7000-9650-000000000999'::uuid,
            '01918342-1234-7000-8000-000000000050'::uuid,
            v_sid, 'Guardian', true, true, v_now, v_now, 0, v_tenant_id
        );
    END IF;

    -- ========================================================================
    -- 5. TIMETABLE SLOTS (10 Sections x 6 Days x 6 Periods = 360 Slots)
    -- ========================================================================
    FOR v_sec_idx IN 1..10 LOOP
        v_cls_idx := v_sec_class_idx[v_sec_idx];
        FOR d IN 1..6 LOOP -- Monday (1) to Saturday (6)
            FOR p IN 1..6 LOOP
                v_sub_idx := ((p + d + v_sec_idx - 3) % 6) + 1; -- Subjects 1..6
                -- Pick a teacher (1..16) conflict-free by shifting with section & period
                j := ((v_sec_idx + p - 2) % 16) + 1;
                SELECT "Id", "FirstName" || ' ' || "LastName"
                INTO v_t_id, v_t_name
                FROM records.staff
                WHERE "TenantId" = v_tenant_id AND "EmployeeCode" = 'EMP' || lpad(j::text, 3, '0');

                v_slot_id := ('01918342-1234-7000-a000-' || lpad(to_hex(v_sec_idx * 100 + d * 10 + p), 12, '0'))::uuid;
                INSERT INTO academics.timetable_slots (
                    "Id", "AcademicYearId", "ClassRoomId", "SectionId", "DayOfWeek", "PeriodNumber",
                    "StartTime", "EndTime", "SubjectId", "SubjectName", "SubjectCode",
                    "TeacherStaffId", "TeacherName", "RoomNumber",
                    "TenantId", "CreatedAt", "UpdatedAt", "RowVersion"
                ) VALUES (
                    v_slot_id, v_acad_year_id, v_class_ids[v_cls_idx], v_sec_ids[v_sec_idx], d, p,
                    v_p_starts[p], v_p_ends[p], v_sub_ids[v_sub_idx], v_sub_names[v_sub_idx], v_sub_codes[v_sub_idx],
                    v_t_id, v_t_name, v_sec_rooms[v_sec_idx],
                    v_tenant_id, v_now, v_now, 0
                ) ON CONFLICT ("TenantId", "SectionId", "DayOfWeek", "PeriodNumber") DO NOTHING;
            END LOOP;
        END LOOP;
    END LOOP;

    -- ========================================================================
    -- 6. TEACHER SUBSTITUTIONS (8 Substitutions for Today & Yesterday)
    -- ========================================================================
    FOR i IN 1..8 LOOP
        v_sec_idx := ((i - 1) % 10) + 1;
        p := ((i - 1) % 5) + 1;
        SELECT "Id", "SubjectName", "TeacherStaffId", "TeacherName"
        INTO v_slot_id, v_term_name, v_t_id, v_t_name
        FROM academics.timetable_slots
        WHERE "TenantId" = v_tenant_id AND "SectionId" = v_sec_ids[v_sec_idx] AND "DayOfWeek" = 1 AND "PeriodNumber" = p
        LIMIT 1;

        IF v_slot_id IS NOT NULL THEN
            j := ((i + 10) % 17) + 1;
            INSERT INTO academics.teacher_substitutions (
                "Id", "Date", "TimetableSlotId", "SectionId", "PeriodNumber", "SubjectName",
                "OriginalTeacherStaffId", "OriginalTeacherName",
                "SubstituteTeacherStaffId", "SubstituteTeacherName",
                "Reason", "Status", "TenantId", "CreatedAt", "UpdatedAt", "RowVersion"
            ) VALUES (
                ('01918342-1234-7000-a100-' || lpad(to_hex(i), 12, '0'))::uuid,
                CASE WHEN i <= 5 THEN v_today ELSE v_today - 1 END,
                v_slot_id, v_sec_ids[v_sec_idx], p, v_term_name,
                v_t_id, v_t_name,
                ('01918342-1234-7000-9100-' || lpad(to_hex(j), 12, '0'))::uuid,
                v_t_first[j] || ' ' || v_t_last[j],
                CASE WHEN i % 2 = 0 THEN 'Medical Leave' ELSE 'Official CBSE Workshop' END,
                'Assigned', v_tenant_id, v_now, v_now, 0
            ) ON CONFLICT ("Id") DO NOTHING;
        END IF;
    END LOOP;

    -- ========================================================================
    -- 7. GRADE SCALE, EXAMS, MARK SHEETS, MARK ENTRIES & REPORT CARDS
    -- ========================================================================
    INSERT INTO academics.grade_scales (
        "Id", "Name", "Type", "IsDefault", "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
    ) VALUES (
        v_gscale_id, 'CBSE 9-Point Scale', 'Letter', true, v_now, v_now, 0, v_tenant_id
    ) ON CONFLICT ("Id") DO NOTHING;

    IF NOT EXISTS (SELECT 1 FROM academics.grade_bands WHERE "GradeScaleId" = v_gscale_id) THEN
        INSERT INTO academics.grade_bands ("MinPercentage", "MaxPercentage", "GradeLabel", "GradePoint", "Description", "GradeScaleId") VALUES
            (91, 100, 'A1', 10.0, 'Outstanding', v_gscale_id),
            (81,  90, 'A2',  9.0, 'Excellent', v_gscale_id),
            (71,  80, 'B1',  8.0, 'Very Good', v_gscale_id),
            (61,  70, 'B2',  7.0, 'Good', v_gscale_id),
            (51,  60, 'C1',  6.0, 'Above Average', v_gscale_id),
            (41,  50, 'C2',  5.0, 'Average', v_gscale_id),
            (33,  40, 'D',   4.0, 'Pass', v_gscale_id),
            ( 0,  32, 'E',   0.0, 'Needs Improvement', v_gscale_id);
    END IF;

    -- Exam 1: PT-1 (Scheduled) & Exam 2: TERM-1 (Published)
    INSERT INTO academics.exams (
        "Id", "AcademicYearId", "TermId", "Name", "Code", "StartDate", "EndDate", "Status",
        "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
    ) VALUES
        (v_exam1_id, v_acad_year_id, v_term1_id, 'Periodic Test 1 (PT-1)', 'PT-1', DATE '2026-07-10', DATE '2026-07-20', 'Scheduled', v_now, v_now, 0, v_tenant_id),
        (v_exam2_id, v_acad_year_id, v_term1_id, 'Term 1 Final Examination', 'TERM-1', DATE '2026-09-15', DATE '2026-09-30', 'Published', v_now, v_now, 0, v_tenant_id)
    ON CONFLICT ("TenantId", "AcademicYearId", "Code") DO NOTHING;

    -- Exam Subjects + Mark Sheets + Mark Entries for TERM-1 (All 5 classes, 5 core subjects, 10 sections, 100 students)
    FOR v_cls_idx IN 1..5 LOOP
        FOR v_sub_idx IN 1..5 LOOP
            v_es_id := ('01918342-1234-7000-b000-' || lpad(to_hex(v_cls_idx * 10 + v_sub_idx), 12, '0'))::uuid;
            INSERT INTO academics.exam_subjects (
                "Id", "ExamId", "SubjectId", "ClassRoomId", "MaxMarks", "PassingMarks", "Weightage", "DisplayOrder",
                "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
            ) VALUES (
                v_es_id, v_exam2_id, v_sub_ids[v_sub_idx], v_class_ids[v_cls_idx], 100, 33, 100, v_sub_idx,
                v_now, v_now, 0, v_tenant_id
            ) ON CONFLICT ("TenantId", "ExamId", "SubjectId", "ClassRoomId") DO NOTHING;

            SELECT "Id" INTO v_es_id FROM academics.exam_subjects
            WHERE "TenantId" = v_tenant_id AND "ExamId" = v_exam2_id AND "SubjectId" = v_sub_ids[v_sub_idx] AND "ClassRoomId" = v_class_ids[v_cls_idx];

            -- 2 sections per class
            FOR k IN 0..1 LOOP
                v_sec_idx := (v_cls_idx - 1) * 2 + 1 + k;
                v_ms_id := ('01918342-1234-7000-b100-' || lpad(to_hex(v_sec_idx * 10 + v_sub_idx), 12, '0'))::uuid;
                v_ms_status := CASE WHEN v_sub_idx <= 4 THEN 'Published' ELSE 'Approved' END;

                INSERT INTO academics.mark_sheets (
                    "Id", "ExamSubjectId", "SectionId", "Status", "Version",
                    "SubmittedByUserId", "SubmittedAt", "ApprovedByUserId", "ApprovedAt",
                    "PublishedByUserId", "PublishedAt", "CreatedAt", "UpdatedAt", "TenantId"
                ) VALUES (
                    v_ms_id, v_es_id, v_sec_ids[v_sec_idx], v_ms_status, 1,
                    v_teacher1_uid, v_now - INTERVAL '5 days',
                    v_admin_user_id, v_now - INTERVAL '3 days',
                    CASE WHEN v_ms_status = 'Published' THEN v_admin_user_id ELSE NULL END,
                    CASE WHEN v_ms_status = 'Published' THEN v_now - INTERVAL '2 days' ELSE NULL END,
                    v_now, v_now, v_tenant_id
                ) ON CONFLICT ("TenantId", "ExamSubjectId", "SectionId") DO NOTHING;

                SELECT "Id" INTO v_ms_id FROM academics.mark_sheets
                WHERE "TenantId" = v_tenant_id AND "ExamSubjectId" = v_es_id AND "SectionId" = v_sec_ids[v_sec_idx];

                -- 10 students in this section
                FOR v_roll IN 1..10 LOOP
                    i := (v_sec_idx - 1) * 10 + v_roll;
                    v_adm := 'ADM-2026-' || lpad(i::text, 3, '0');
                    SELECT "Id" INTO v_sid FROM records.students WHERE "TenantId" = v_tenant_id AND "AdmissionNumber" = v_adm;

                    v_me_id := ('01918342-1234-7000-b200-' || lpad(to_hex(i * 10 + v_sub_idx), 12, '0'))::uuid;
                    v_is_absent := (i % 29 = 0 AND v_sub_idx = 3);
                    v_marks := CASE WHEN v_is_absent THEN NULL ELSE (52 + ((i * 7 + v_sub_idx * 11) % 46))::numeric(5,2) END;

                    INSERT INTO academics.mark_entries (
                        "Id", "MarkSheetId", "StudentId", "MarksObtained", "IsAbsent", "IsExempt",
                        "Remarks", "Version", "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
                    ) VALUES (
                        v_me_id, v_ms_id, v_sid, v_marks, v_is_absent, false,
                        CASE WHEN v_is_absent THEN 'Absent on exam day'
                             WHEN v_marks >= 90 THEN 'Excellent performance'
                             WHEN v_marks >= 75 THEN 'Good understanding'
                             ELSE 'Keep practicing' END,
                        1, v_now, v_now, 0, v_tenant_id
                    ) ON CONFLICT ("TenantId", "MarkSheetId", "StudentId") DO NOTHING;
                END LOOP;
            END LOOP;
        END LOOP;
    END LOOP;

    -- Report Cards for TERM-1 (100 students)
    FOR i IN 1..100 LOOP
        v_adm := 'ADM-2026-' || lpad(i::text, 3, '0');
        SELECT "Id" INTO v_sid FROM records.students WHERE "TenantId" = v_tenant_id AND "AdmissionNumber" = v_adm;
        v_rc_id := ('01918342-1234-7000-b300-' || lpad(to_hex(i), 12, '0'))::uuid;

        SELECT COALESCE(SUM("MarksObtained"), 0) INTO v_total_marks
        FROM academics.mark_entries
        WHERE "TenantId" = v_tenant_id AND "StudentId" = v_sid;

        v_pct := ROUND((v_total_marks / 500.0) * 100.0, 2);
        v_grade := CASE
            WHEN v_pct >= 91 THEN 'A1'
            WHEN v_pct >= 81 THEN 'A2'
            WHEN v_pct >= 71 THEN 'B1'
            WHEN v_pct >= 61 THEN 'B2'
            WHEN v_pct >= 51 THEN 'C1'
            WHEN v_pct >= 41 THEN 'C2'
            ELSE 'D'
        END;

        IF NOT EXISTS (SELECT 1 FROM academics.report_cards WHERE "TenantId" = v_tenant_id AND "StudentId" = v_sid AND "ExamId" = v_exam2_id) THEN
            INSERT INTO academics.report_cards (
                "Id", "StudentId", "AcademicYearId", "TermId", "ExamId", "Version",
                "TotalMarksObtained", "MaxPossibleMarks", "Percentage", "OverallGrade", "Rank",
                "AttendanceDaysTotal", "AttendanceDaysPresent", "AttendancePercentage",
                "TeacherRemarks", "PdfBlobKey", "Status", "PublishedAt",
                "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
            ) VALUES (
                v_rc_id, v_sid, v_acad_year_id, v_term1_id, v_exam2_id, 1,
                v_total_marks, 500.00, v_pct, v_grade, ((i - 1) % 10) + 1,
                15, 13 + (i % 3), ROUND(((13 + (i % 3)) / 15.0) * 100.0, 2),
                'Consistent effort in Term 1. Keep up the good work!',
                'report-cards/2026-27/term1/' || v_adm || '.pdf',
                'Published', v_now - INTERVAL '1 day', v_now, v_now, 0, v_tenant_id
            );
        END IF;
    END LOOP;

    -- ========================================================================
    -- 8. ATTENDANCE SESSIONS & ENTRIES (Last 15 Days x 10 Sections = 150 Sessions)
    -- ========================================================================
    FOR v_sec_idx IN 1..10 LOOP
        SELECT "Id" INTO v_t_id FROM records.staff
        WHERE "TenantId" = v_tenant_id AND "EmployeeCode" = 'EMP' || lpad(v_sec_idx::text, 3, '0');

        FOR d IN 0..14 LOOP
            v_att_date := v_today - d;
            -- Skip Sundays (DOW = 0)
            IF EXTRACT(DOW FROM v_att_date) = 0 THEN
                CONTINUE;
            END IF;

            v_sess_id := ('01918342-1234-7000-c000-' || lpad(to_hex(v_sec_idx * 100 + d), 12, '0'))::uuid;
            IF NOT EXISTS (
                SELECT 1 FROM attendance.attendance_sessions
                WHERE "TenantId" = v_tenant_id AND "SectionId" = v_sec_ids[v_sec_idx] AND "Date" = v_att_date AND "Period" IS NULL
            ) THEN
                INSERT INTO attendance.attendance_sessions (
                    "Id", "AcademicYearId", "SectionId", "Date", "Period", "TakenByStaffId",
                    "Status", "SubmittedAt", "SubmittedByUserId", "CreatedAt", "UpdatedAt", "TenantId"
                ) VALUES (
                    v_sess_id, v_acad_year_id, v_sec_ids[v_sec_idx], v_att_date, NULL, v_t_id,
                    'Submitted', v_att_date + TIME '09:00:00', v_teacher1_uid, v_now, v_now, v_tenant_id
                ) ON CONFLICT ("Id") DO NOTHING;
            END IF;

            SELECT "Id" INTO v_sess_id FROM attendance.attendance_sessions
            WHERE "TenantId" = v_tenant_id AND "SectionId" = v_sec_ids[v_sec_idx] AND "Date" = v_att_date AND "Period" IS NULL;

            FOR v_roll IN 1..10 LOOP
                i := (v_sec_idx - 1) * 10 + v_roll;
                v_adm := 'ADM-2026-' || lpad(i::text, 3, '0');
                SELECT "Id" INTO v_sid FROM records.students WHERE "TenantId" = v_tenant_id AND "AdmissionNumber" = v_adm;

                IF NOT EXISTS (
                    SELECT 1 FROM attendance.attendance_entries
                    WHERE "TenantId" = v_tenant_id AND "SessionId" = v_sess_id AND "StudentId" = v_sid
                ) THEN
                    v_sync_seq := nextval('attendance.sync_seq_generator');
                    v_att_status := CASE
                        WHEN ((i + d) % 13 = 0) THEN 'Absent'
                        WHEN ((i + d) % 17 = 0) THEN 'Late'
                        ELSE 'Present'
                    END;

                    INSERT INTO attendance.attendance_entries (
                        "Id", "SessionId", "StudentId", "Status", "Remarks",
                        "ClientMarkedAt", "SyncSeq", "CreatedAt", "UpdatedAt", "TenantId"
                    ) VALUES (
                        ('01918342-1234-7000-c100-' || lpad(to_hex(v_sec_idx * 1000 + d * 20 + v_roll), 12, '0'))::uuid,
                        v_sess_id, v_sid, v_att_status,
                        CASE WHEN v_att_status = 'Absent' THEN 'Parent informed'
                             WHEN v_att_status = 'Late' THEN 'Bus delayed'
                             ELSE NULL END,
                        v_att_date + TIME '08:50:00', v_sync_seq, v_now, v_now, v_tenant_id
                    );
                END IF;
            END LOOP;
        END LOOP;
    END LOOP;

    -- ========================================================================
    -- 9. LEAVE REQUESTS (25 Leave Requests across Sections)
    -- ========================================================================
    FOR i IN 1..25 LOOP
        v_sec_idx := ((i - 1) % 10) + 1;
        v_adm := 'ADM-2026-' || lpad(((v_sec_idx - 1) * 10 + ((i % 5) + 1))::text, 3, '0');
        SELECT "Id" INTO v_sid FROM records.students WHERE "TenantId" = v_tenant_id AND "AdmissionNumber" = v_adm;

        v_leave_id := ('01918342-1234-7000-c200-' || lpad(to_hex(i), 12, '0'))::uuid;
        v_leave_cat := CASE (i % 3) WHEN 0 THEN 'Medical' WHEN 1 THEN 'FamilyEvent' ELSE 'Other' END;
        v_leave_stat := CASE (i % 4) WHEN 0 THEN 'Pending' WHEN 1 THEN 'Approved' WHEN 2 THEN 'Approved' ELSE 'Rejected' END;

        INSERT INTO attendance.leave_requests (
            "Id", "StudentId", "SectionId", "StartDate", "EndDate", "Category", "Reason",
            "Status", "RequestedByUserId", "DecidedByUserId", "DecidedAt", "DecisionNotes",
            "TenantId", "CreatedAt", "UpdatedAt", "RowVersion"
        ) VALUES (
            v_leave_id, v_sid, v_sec_ids[v_sec_idx], v_today + (i % 5), v_today + (i % 5) + 1,
            v_leave_cat,
            CASE v_leave_cat WHEN 'Medical' THEN 'Viral fever and doctor advised rest'
                             WHEN 'FamilyEvent' THEN 'Attending sister wedding out of station'
                             ELSE 'Personal family work' END,
            v_leave_stat, v_parent1_uid,
            CASE WHEN v_leave_stat <> 'Pending' THEN v_teacher1_uid ELSE NULL END,
            CASE WHEN v_leave_stat <> 'Pending' THEN v_now - INTERVAL '1 day' ELSE NULL END,
            CASE WHEN v_leave_stat = 'Approved' THEN 'Approved by Class Teacher'
                 WHEN v_leave_stat = 'Rejected' THEN 'Exam week - attendance mandatory'
                 ELSE NULL END,
            v_tenant_id, v_now, v_now, 0
        ) ON CONFLICT ("Id") DO NOTHING;
    END LOOP;

    -- ========================================================================
    -- 10. HOMEWORK ASSIGNMENTS & COMPLETIONS (30 Assignments across 10 Sections)
    -- ========================================================================
    FOR v_sec_idx IN 1..10 LOOP
        FOR k IN 1..3 LOOP
            v_hw_id := ('01918342-1234-7000-d000-' || lpad(to_hex(v_sec_idx * 10 + k), 12, '0'))::uuid;
            INSERT INTO academics.homework_assignments (
                "Id", "SectionId", "SubjectId", "SubjectName", "Title", "Instructions",
                "AssignedDate", "DueDate", "PublishedByUserId",
                "TenantId", "CreatedAt", "UpdatedAt", "RowVersion"
            ) VALUES (
                v_hw_id, v_sec_ids[v_sec_idx], v_sub_ids[k], v_sub_names[k],
                v_sub_names[k] || ' Practice Worksheet #' || k::text,
                'Complete all exercises from Chapter ' || (k + 2)::text || ' in your fair notebook and submit before morning assembly.',
                v_today - 2, v_today + k + 1, v_teacher1_uid,
                v_tenant_id, v_now, v_now, 0
            ) ON CONFLICT ("Id") DO NOTHING;

            -- Mark first 6 students in each section as completed for homework 1
            IF k = 1 THEN
                FOR v_roll IN 1..6 LOOP
                    i := (v_sec_idx - 1) * 10 + v_roll;
                    v_adm := 'ADM-2026-' || lpad(i::text, 3, '0');
                    SELECT "Id" INTO v_sid FROM records.students WHERE "TenantId" = v_tenant_id AND "AdmissionNumber" = v_adm;

                    INSERT INTO academics.homework_completions (
                        "Id", "HomeworkAssignmentId", "StudentId", "IsCompleted", "MarkedAt", "MarkedByUserId",
                        "TenantId", "CreatedAt", "UpdatedAt", "RowVersion"
                    ) VALUES (
                        ('01918342-1234-7000-d100-' || lpad(to_hex(v_sec_idx * 20 + v_roll), 12, '0'))::uuid,
                        v_hw_id, v_sid, true, v_now, v_teacher1_uid, v_tenant_id, v_now, v_now, 0
                    ) ON CONFLICT ("TenantId", "HomeworkAssignmentId", "StudentId") DO NOTHING;
                END LOOP;
            END IF;
        END LOOP;
    END LOOP;

    -- ========================================================================
    -- 11. FEES MODULE (Structures, 200 Invoices, Line Items & Payments)
    -- ========================================================================
    FOR v_cls_idx IN 1..5 LOOP
        v_tuition := 3500 - ((v_cls_idx - 1) * 250);
        -- Term 1 & Term 2 Fee Structures per class
        FOR k IN 1..2 LOOP
            v_fs_id := ('01918342-1234-7000-e000-' || lpad(to_hex(v_cls_idx * 10 + k), 12, '0'))::uuid;
            v_term_name := CASE WHEN k = 1 THEN 'April 2026' ELSE 'October 2026' END;
            v_due_date  := CASE WHEN k = 1 THEN DATE '2026-04-15' ELSE v_today + 10 END;

            INSERT INTO fees.fee_structures (
                "Id", "AcademicYearId", "ClassRoomId", "ClassName", "TermName", "DueDate",
                "UpiVpa", "IsActive", "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
            ) VALUES (
                v_fs_id, v_acad_year_id, v_class_ids[v_cls_idx], v_class_names[v_cls_idx], v_term_name, v_due_date,
                'dpsbokaro@sbi', true, v_now, v_now, 0, v_tenant_id
            ) ON CONFLICT ("Id") DO NOTHING;

            IF NOT EXISTS (SELECT 1 FROM fees.fee_structure_items WHERE "FeeStructureId" = v_fs_id) THEN
                INSERT INTO fees.fee_structure_items ("HeadName", "Category", "Amount", "IsMandatory", "FeeStructureId") VALUES
                    ('Tuition Fee', 'Tuition', v_tuition, true, v_fs_id),
                    ('Computer Lab Fee', 'Lab', 600.00, true, v_fs_id),
                    ('Activity & Sports Fee', 'Activity', 400.00, true, v_fs_id);
            END IF;
        END LOOP;
    END LOOP;

    -- Invoices for all 100 students (Term 1 & Term 2 = 200 invoices)
    FOR i IN 1..100 LOOP
        v_sec_idx := ((i - 1) / 10) + 1;
        v_cls_idx := v_sec_class_idx[v_sec_idx];
        v_adm     := 'ADM-2026-' || lpad(i::text, 3, '0');
        SELECT "Id", "FirstName" || ' ' || "LastName" INTO v_sid, v_fn
        FROM records.students WHERE "TenantId" = v_tenant_id AND "AdmissionNumber" = v_adm;

        v_tuition := 3500 - ((v_cls_idx - 1) * 250);
        v_net     := v_tuition + 1000.00; -- Tuition + Lab (600) + Activity (400)

        FOR k IN 1..2 LOOP
            v_fs_id     := ('01918342-1234-7000-e000-' || lpad(to_hex(v_cls_idx * 10 + k), 12, '0'))::uuid;
            v_term_name := CASE WHEN k = 1 THEN 'April 2026' ELSE 'October 2026' END;
            v_due_date  := CASE WHEN k = 1 THEN DATE '2026-04-15' ELSE v_today + 10 END;
            v_inv_num   := 'INV-2026-' || CASE WHEN k = 1 THEN '04-' ELSE '10-' END || lpad(i::text, 3, '0');
            v_inv_id    := ('01918342-1234-7000-e100-' || lpad(to_hex(i * 10 + k), 12, '0'))::uuid;

            -- 60% Paid, 20% Partial, 20% Pending
            IF k = 1 THEN
                v_inv_status := CASE WHEN i % 5 = 0 THEN 'Partial' ELSE 'Paid' END;
            ELSE
                v_inv_status := CASE
                    WHEN (i % 5) IN (1, 2, 3) THEN 'Paid'
                    WHEN (i % 5) = 4 THEN 'Partial'
                    ELSE 'Pending'
                END;
            END IF;

            v_paid := CASE
                WHEN v_inv_status = 'Paid' THEN v_net
                WHEN v_inv_status = 'Partial' THEN 2000.00
                ELSE 0.00
            END;

            INSERT INTO fees.fee_invoices (
                "Id", "FeeStructureId", "StudentId", "StudentName", "AdmissionNumber", "ClassName",
                "InvoiceNumber", "TermName", "DueDate", "UpiVpa",
                "SubtotalAmount", "ConcessionAmount", "LateFeeAmount", "NetAmount", "PaidAmount",
                "Status", "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
            ) VALUES (
                v_inv_id, v_fs_id, v_sid, v_fn, v_adm, v_class_names[v_cls_idx] || '-' || v_sec_names[v_sec_idx],
                v_inv_num, v_term_name, v_due_date, 'dpsbokaro@sbi',
                v_net, 0.00, 0.00, v_net, v_paid,
                v_inv_status, v_now, v_now, 0, v_tenant_id
            ) ON CONFLICT ("TenantId", "InvoiceNumber") DO NOTHING;

            SELECT "Id" INTO v_inv_id FROM fees.fee_invoices WHERE "TenantId" = v_tenant_id AND "InvoiceNumber" = v_inv_num;

            IF NOT EXISTS (SELECT 1 FROM fees.fee_invoice_line_items WHERE "FeeInvoiceId" = v_inv_id) THEN
                INSERT INTO fees.fee_invoice_line_items ("HeadName", "Category", "Amount", "FeeInvoiceId") VALUES
                    ('Tuition Fee', 'Tuition', v_tuition, v_inv_id),
                    ('Computer Lab Fee', 'Lab', 600.00, v_inv_id),
                    ('Activity & Sports Fee', 'Activity', 400.00, v_inv_id);
            END IF;

            IF v_paid > 0 THEN
                v_pay_id := ('01918342-1234-7000-e200-' || lpad(to_hex(i * 10 + k), 12, '0'))::uuid;
                INSERT INTO fees.fee_payments (
                    "Id", "FeeInvoiceId", "StudentId", "Amount", "Method", "Status",
                    "MerchantTransactionRef", "ReceiptNumber", "VerificationHash",
                    "PaidAt", "CollectedByUserId", "Notes", "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
                ) VALUES (
                    v_pay_id, v_inv_id, v_sid, v_paid,
                    CASE WHEN i % 2 = 0 THEN 'UpiIntent' ELSE 'Cash' END,
                    'Succeeded',
                    'TXN-' || v_inv_num,
                    'RCP/2026/' || lpad((i * 10 + k)::text, 5, '0'),
                    'HASH-' || v_inv_num,
                    v_now - INTERVAL '3 days', v_admin_user_id,
                    'Seeded fee payment', v_now, v_now, 0, v_tenant_id
                ) ON CONFLICT ("TenantId", "MerchantTransactionRef") DO NOTHING;
            END IF;
        END LOOP;
    END LOOP;

    -- ========================================================================
    -- 12. MESSAGING / CIRCULARS (5 School-wide Announcements)
    -- ========================================================================
    INSERT INTO messaging.notifications (
        "Id", "SenderUserId", "SenderRole", "Type", "Priority", "Title", "Body",
        "AudienceType", "RequiresAction", "Status", "Attachments",
        "CreatedAt", "UpdatedAt", "RowVersion", "TenantId"
    ) VALUES
        ('01918342-1234-7000-f000-000000000001', v_admin_user_id, 'SchoolAdmin', 5, 2,
         'Annual Sports Day 2026', 'Annual Sports Day will be held on 15th December at the Main School Ground. Parents are cordially invited.',
         5, false, 4, ARRAY[]::text[], v_now - INTERVAL '4 days', v_now - INTERVAL '4 days', 0, v_tenant_id),
        ('01918342-1234-7000-f000-000000000002', v_admin_user_id, 'SchoolAdmin', 5, 2,
         'Parent-Teacher Meeting (PTM)', 'PTM for Classes 6 to 10 is scheduled for this Saturday from 09:00 AM to 01:00 PM.',
         5, true, 4, ARRAY[]::text[], v_now - INTERVAL '2 days', v_now - INTERVAL '2 days', 0, v_tenant_id),
        ('01918342-1234-7000-f000-000000000003', v_admin_user_id, 'SchoolAdmin', 3, 2,
         'Term 1 Report Cards Published', 'Term 1 Examination results and digital report cards are now available in the Vidyalaya Parent App.',
         5, false, 4, ARRAY[]::text[], v_now - INTERVAL '1 day', v_now - INTERVAL '1 day', 0, v_tenant_id),
        ('01918342-1234-7000-f000-000000000004', v_admin_user_id, 'SchoolAdmin', 6, 3,
         'Fee Payment Reminder', 'Kindly clear any pending October 2026 term fee dues before the 10th to avoid late fee charges.',
         5, false, 4, ARRAY[]::text[], v_now - INTERVAL '12 hours', v_now - INTERVAL '12 hours', 0, v_tenant_id),
        ('01918342-1234-7000-f000-000000000005', v_admin_user_id, 'SchoolAdmin', 5, 2,
         'Winter Uniform Schedule', 'Students are requested to wear full winter uniform starting Monday.',
         5, false, 4, ARRAY[]::text[], v_now - INTERVAL '6 hours', v_now - INTERVAL '6 hours', 0, v_tenant_id)
    ON CONFLICT ("Id") DO NOTHING;

END $$;

COMMIT;
