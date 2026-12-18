import 'package:dio/dio.dart';
import 'auth_interceptor.dart';

class VidyalayaApiClient {
  final Dio dio;

  VidyalayaApiClient({
    required String baseUrl,
    required TokenStorage tokenStorage,
    void Function()? onSessionExpired,
  }) : dio = Dio(BaseOptions(
          baseUrl: baseUrl,
          connectTimeout: const Duration(seconds: 15),
          receiveTimeout: const Duration(seconds: 15),
          headers: {'Content-Type': 'application/json'},
        )) {
    dio.interceptors.add(AuthInterceptor(
      dio: dio,
      tokenStorage: tokenStorage,
      onSessionExpired: onSessionExpired,
    ));
  }

  // Auth & Profile Endpoints
  Future<Map<String, dynamic>> parentLogin({
    required String mobile,
    required String pin,
    required String deviceName,
    required String platform,
  }) async {
    final response = await dio.post('/api/v1/auth/parent/login', data: {
      'mobile': mobile,
      'pin': pin,
      'deviceName': deviceName,
      'platform': platform,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> staffLogin({
    required String email,
    required String password,
    required String deviceName,
    required String platform,
  }) async {
    final response = await dio.post('/api/v1/auth/staff/login', data: {
      'email': email,
      'password': password,
      'deviceName': deviceName,
      'platform': platform,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> verifySuperAdminMfa({
    required String mfaChallengeToken,
    required String masterPin,
    String? deviceName,
    String? platform,
  }) async {
    final response = await dio.post('/api/v1/auth/mfa/verify', data: {
      'mfaChallengeToken': mfaChallengeToken,
      'masterPin': masterPin,
      if (deviceName != null) 'deviceName': deviceName,
      if (platform != null) 'platform': platform,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<void> changePassword({
    required String currentPassword,
    required String newPassword,
  }) async {
    await dio.post('/api/v1/auth/change-password', data: {
      'currentPassword': currentPassword,
      'newPassword': newPassword,
    });
  }

  Future<void> changePin({
    required String currentPin,
    required String newPin,
  }) async {
    await dio.post('/api/v1/auth/change-pin', data: {
      'currentPin': currentPin,
      'newPin': newPin,
    });
  }

  // Platform SuperAdmin
  Future<Map<String, dynamic>> getPlatformOverview() async {
    final response = await dio.get('/api/v1/platform/overview');
    return response.data as Map<String, dynamic>;
  }

  Future<List<dynamic>> getPlatformSchoolsSummary(
      {int page = 1, int pageSize = 50}) async {
    final response =
        await dio.get('/api/v1/platform/schools/summary', queryParameters: {
      'page': page,
      'pageSize': pageSize,
    });
    return response.data as List<dynamic>;
  }

  Future<List<dynamic>> getPlatformSchools(
      {int page = 1, int pageSize = 50}) async {
    final response =
        await dio.get('/api/v1/platform/schools', queryParameters: {
      'page': page,
      'pageSize': pageSize,
    });
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> createPlatformSchool({
    required String name,
    required String code,
    required String board,
    required String timeZone,
    required int maxStudents,
    required String contactEmail,
    required String contactMobile,
    String? principalName,
    String? principalEmail,
    String? principalMobile,
    String? principalTemporaryPassword,
  }) async {
    final response = await dio.post('/api/v1/platform/schools', data: {
      'name': name,
      'code': code,
      'board': board,
      'timeZone': timeZone,
      'maxStudents': maxStudents,
      'contactEmail': contactEmail,
      'contactMobile': contactMobile,
      if (principalName != null && principalName.isNotEmpty)
        'principalName': principalName,
      if (principalEmail != null && principalEmail.isNotEmpty)
        'principalEmail': principalEmail,
      if (principalMobile != null && principalMobile.isNotEmpty)
        'principalMobile': principalMobile,
      if (principalTemporaryPassword != null &&
          principalTemporaryPassword.isNotEmpty)
        'principalTemporaryPassword': principalTemporaryPassword,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<void> suspendPlatformSchool(String schoolId, String reason) async {
    await dio.put('/api/v1/platform/schools/$schoolId/suspend',
        data: {'reason': reason});
  }

  Future<void> reactivatePlatformSchool(String schoolId) async {
    await dio.put('/api/v1/platform/schools/$schoolId/reactivate');
  }

  Future<void> updatePlatformSchoolLimits(
    String schoolId, {
    int? maxStudents,
  }) async {
    await dio.put('/api/v1/platform/schools/$schoolId/limits', data: {
      if (maxStudents != null) 'maxStudents': maxStudents,
    });
  }

  Future<Map<String, dynamic>> resetSchoolPrincipalPassword(
    String schoolId, {
    String? temporaryPassword,
  }) async {
    final response = await dio.post(
      '/api/v1/platform/schools/$schoolId/reset-principal-password',
      data: {
        if (temporaryPassword != null && temporaryPassword.isNotEmpty)
          'temporaryPassword': temporaryPassword,
      },
    );
    return response.data as Map<String, dynamic>;
  }

  Future<void> updatePlatformSchoolBilling(
    String schoolId, {
    required String paymentMode,
    required String paymentStatus,
    required String subscriptionPlan,
    required String billingCycle,
    required double subscriptionAmount,
    String? lastPaymentDate,
    String? nextDueDate,
    String? paymentReference,
    String? billingNotes,
  }) async {
    await dio.put('/api/v1/platform/schools/$schoolId/billing', data: {
      'paymentMode': paymentMode,
      'paymentStatus': paymentStatus,
      'subscriptionPlan': subscriptionPlan,
      'billingCycle': billingCycle,
      'subscriptionAmount': subscriptionAmount,
      if (lastPaymentDate != null && lastPaymentDate.isNotEmpty)
        'lastPaymentDate': lastPaymentDate,
      if (nextDueDate != null && nextDueDate.isNotEmpty)
        'nextDueDate': nextDueDate,
      if (paymentReference != null && paymentReference.isNotEmpty)
        'paymentReference': paymentReference,
      if (billingNotes != null && billingNotes.isNotEmpty)
        'billingNotes': billingNotes,
    });
  }

  Future<List<dynamic>> getPlatformSchoolPayments(String schoolId) async {
    final response =
        await dio.get('/api/v1/platform/schools/$schoolId/payments');
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> recordPlatformSchoolPayment(
    String schoolId, {
    required double amount,
    required String paymentMode,
    required String paymentStatus,
    required String paidOn,
    String? periodLabel,
    String? referenceNumber,
    String? notes,
    String? nextDueDate,
  }) async {
    final response = await dio.post(
      '/api/v1/platform/schools/$schoolId/payments',
      data: {
        'amount': amount,
        'paymentMode': paymentMode,
        'paymentStatus': paymentStatus,
        'paidOn': paidOn,
        if (periodLabel != null && periodLabel.isNotEmpty)
          'periodLabel': periodLabel,
        if (referenceNumber != null && referenceNumber.isNotEmpty)
          'referenceNumber': referenceNumber,
        if (notes != null && notes.isNotEmpty) 'notes': notes,
        if (nextDueDate != null && nextDueDate.isNotEmpty)
          'nextDueDate': nextDueDate,
      },
    );
    return response.data as Map<String, dynamic>;
  }

  Future<List<dynamic>> getPlatformLogins({
    String? schoolId,
    String? role,
    String? action,
    int page = 1,
    int pageSize = 50,
  }) async {
    final response = await dio.get('/api/v1/platform/logins', queryParameters: {
      if (schoolId != null && schoolId.isNotEmpty) 'schoolId': schoolId,
      if (role != null && role.isNotEmpty) 'role': role,
      if (action != null && action.isNotEmpty) 'action': action,
      'page': page,
      'pageSize': pageSize,
    });
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> switchSchool(String targetTenantId) async {
    final response = await dio.post('/api/v1/auth/switch-school', data: {
      'targetTenantId': targetTenantId,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> getMe() async {
    final response = await dio.get('/api/v1/me');
    return response.data as Map<String, dynamic>;
  }

  Future<List<dynamic>> getMemberships() async {
    final response = await dio.get('/api/v1/me/memberships');
    return response.data as List<dynamic>;
  }

  // Students & Records
  Future<List<dynamic>> searchStudents({
    String? query,
    String? classId,
    String? sectionId,
    int? page,
    int? pageSize,
  }) async {
    final res = await searchStudentsPaged(
      query: query,
      classId: classId,
      sectionId: sectionId,
      page: page,
      pageSize: pageSize,
    );
    return res.items;
  }

  Future<({List<dynamic> items, int totalCount})> searchStudentsPaged({
    String? query,
    String? classId,
    String? sectionId,
    int? page,
    int? pageSize,
  }) async {
    final response = await dio.get('/api/v1/students/search', queryParameters: {
      if (query != null && query.isNotEmpty) 'q': query,
      if (classId != null) 'classId': classId,
      if (sectionId != null) 'sectionId': sectionId,
      if (page != null) 'page': page,
      if (pageSize != null) 'pageSize': pageSize,
    });
    final items = response.data as List<dynamic>;
    final headerVal = response.headers.value('X-Total-Count') ??
        response.headers.value('x-total-count');
    final parsedTotal = headerVal != null ? int.tryParse(headerVal) : null;
    return (items: items, totalCount: parsedTotal ?? items.length);
  }

  Future<List<dynamic>> getLinkedChildren(String mobile) async {
    final response = await dio
        .get('/api/v1/guardians/children', queryParameters: {'mobile': mobile});
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> getStudentById(String studentId) async {
    final response = await dio.get('/api/v1/students/$studentId');
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> issueStudentCertificate(
    String studentId, {
    required String type,
    required String className,
    required String details,
    required String operationId,
    String? academicYear,
    String language = 'en',
  }) async {
    final response = await dio.post(
      '/api/v1/records/certificates/students/$studentId/issue',
      data: {
        'type': type,
        'className': className,
        'details': details,
        'opId': operationId,
        if (academicYear != null) 'academicYear': academicYear,
        'language': language,
      },
    );
    return response.data as Map<String, dynamic>;
  }

  Future<List<dynamic>> getIssuedCertificates(
      {String? studentId, String? type}) async {
    final response = await dio.get(
      '/api/v1/records/certificates/',
      queryParameters: {
        if (studentId != null) 'studentId': studentId,
        if (type != null) 'type': type,
      },
    );
    return response.data as List<dynamic>;
  }

  Future<List<int>> downloadIssuedCertificatePdfBytes(String issuanceId) async {
    final response = await dio.get<List<int>>(
      '/api/v1/records/certificates/$issuanceId/pdf',
      options: Options(responseType: ResponseType.bytes),
    );
    return response.data ?? <int>[];
  }

  Future<Map<String, dynamic>> createStudent(
      Map<String, dynamic> payload) async {
    final response = await dio.post('/api/v1/students', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> updateStudent(
      String studentId, Map<String, dynamic> payload) async {
    final response = await dio.put('/api/v1/students/$studentId', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> getStudentElectives(
    String studentId, {
    String? academicYearId,
  }) async {
    final response = await dio.get(
      '/api/v1/students/$studentId/electives',
      queryParameters: {
        if (academicYearId != null && academicYearId.isNotEmpty)
          'academicYearId': academicYearId,
      },
    );
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> setStudentElectives(
    String studentId,
    List<String> subjectIds, {
    String? academicYearId,
  }) async {
    final response = await dio.put(
      '/api/v1/students/$studentId/electives',
      data: {
        'subjectIds': subjectIds,
        if (academicYearId != null && academicYearId.isNotEmpty)
          'academicYearId': academicYearId,
      },
    );
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> getSectionElectives(
    String sectionId, {
    String? academicYearId,
  }) async {
    final response = await dio.get(
      '/api/v1/sections/$sectionId/electives',
      queryParameters: {
        if (academicYearId != null && academicYearId.isNotEmpty)
          'academicYearId': academicYearId,
      },
    );
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> bulkSetSectionElectives(
    String sectionId,
    String subjectId,
    List<String> selectedStudentIds, {
    String? academicYearId,
  }) async {
    final response = await dio.put(
      '/api/v1/sections/$sectionId/electives/bulk',
      data: {
        'subjectId': subjectId,
        'selectedStudentIds': selectedStudentIds,
        if (academicYearId != null && academicYearId.isNotEmpty)
          'academicYearId': academicYearId,
      },
    );
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> linkGuardian(
      String studentId, Map<String, dynamic> payload) async {
    final response =
        await dio.post('/api/v1/students/$studentId/guardians', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<void> deleteStudent(String studentId) async {
    await dio.delete('/api/v1/students/$studentId');
  }

  Future<List<dynamic>> getAcademicYears() async {
    final response = await dio.get('/api/v1/schools/current/academic/years');
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> createAcademicYear(
      Map<String, dynamic> payload) async {
    final response =
        await dio.post('/api/v1/schools/current/academic/years', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<List<dynamic>> getAcademicClasses() async {
    final response = await dio.get('/api/v1/schools/current/academic/classes');
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> createAcademicClass(
      Map<String, dynamic> payload) async {
    final response = await dio.post('/api/v1/schools/current/academic/classes',
        data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> createAcademicSection(
      Map<String, dynamic> payload) async {
    final response = await dio.post('/api/v1/schools/current/academic/sections',
        data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<List<dynamic>> getAcademicSubjects() async {
    final response = await dio.get('/api/v1/schools/current/academic/subjects');
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> createAcademicSubject(
      Map<String, dynamic> payload) async {
    final response = await dio.post('/api/v1/schools/current/academic/subjects',
        data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<List<dynamic>> getClassSubjects(String classId) async {
    final response = await dio.get(
        '/api/v1/schools/current/academic/classes/$classId/subjects');
    return response.data as List<dynamic>;
  }

  Future<List<dynamic>> setClassSubjects(
      String classId, List<Map<String, dynamic>> items) async {
    final response = await dio.put(
      '/api/v1/schools/current/academic/classes/$classId/subjects',
      data: {'items': items},
    );
    return response.data as List<dynamic>;
  }

  // Staff & Teachers (Master Data)
  Future<List<dynamic>> getStaffList({String? role, String? query}) async {
    final response = await dio.get('/api/v1/staff', queryParameters: {
      if (role != null && role != 'All') 'role': role,
      if (query != null && query.isNotEmpty) 'q': query,
    });
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> getStaffById(String staffId) async {
    final response = await dio.get('/api/v1/staff/$staffId');
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> createStaff(Map<String, dynamic> payload) async {
    final response = await dio.post('/api/v1/staff', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> updateStaff(
      String staffId, Map<String, dynamic> payload) async {
    final response = await dio.put('/api/v1/staff/$staffId', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> issueStaffCredentials(
    String staffId, {
    String? temporaryPassword,
  }) async {
    final response = await dio.post(
      '/api/v1/staff/$staffId/credentials',
      data: {
        if (temporaryPassword != null && temporaryPassword.trim().isNotEmpty)
          'temporaryPassword': temporaryPassword.trim(),
      },
    );
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> resetGuardianPin(
    String guardianId, {
    String? temporaryPin,
  }) async {
    final response = await dio.post(
      '/api/v1/guardians/$guardianId/reset-pin',
      data: {
        if (temporaryPin != null && temporaryPin.trim().isNotEmpty)
          'temporaryPin': temporaryPin.trim(),
      },
    );
    return response.data as Map<String, dynamic>;
  }

  Future<void> deleteStaff(String staffId) async {
    await dio.delete('/api/v1/staff/$staffId');
  }

  Future<List<dynamic>> getTeachingAssignments(
      {String? sectionId, String? staffId}) async {
    final response =
        await dio.get('/api/v1/staff/assignments', queryParameters: {
      if (sectionId != null) 'sectionId': sectionId,
      if (staffId != null) 'staffId': staffId,
    });
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> assignTeacher(
      String staffId, Map<String, dynamic> payload) async {
    final response =
        await dio.post('/api/v1/staff/$staffId/assignments', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<void> removeTeachingAssignment(String assignmentId) async {
    await dio.delete('/api/v1/staff/assignments/$assignmentId');
  }

  Future<List<dynamic>> getStudentResults(String studentId) async {
    final response = await dio.get('/api/v1/students/$studentId/results');
    return response.data as List<dynamic>;
  }

  // Attendance & Offline Sync
  Future<Map<String, dynamic>> getOrCreateAttendanceSession({
    required String sectionId,
    required String date,
    int? period,
  }) async {
    final response =
        await dio.get('/api/v1/attendance/sessions', queryParameters: {
      'sectionId': sectionId,
      'date': date,
      if (period != null) 'period': period,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> submitAttendanceSession({
    required String sessionId,
    required List<Map<String, dynamic>> entries,
    String? opId,
  }) async {
    final response =
        await dio.put('/api/v1/attendance/sessions/$sessionId', data: {
      'entries': entries,
      if (opId != null) 'opId': opId,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> syncPush({
    String? clientId,
    String? clientVersion,
    required List<Map<String, dynamic>> operations,
  }) async {
    final response = await dio.post('/api/v1/sync/push', data: {
      if (clientId != null) 'clientId': clientId,
      if (clientVersion != null) 'clientVersion': clientVersion,
      'operations': operations,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> syncPull(
      {String scope = 'attendance', int cursor = 0, int limit = 100}) async {
    final response = await dio.get('/api/v1/sync/pull', queryParameters: {
      'scope': scope,
      'cursor': cursor,
      'limit': limit,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> getStudentAttendance(String studentId) async {
    final response = await dio.get('/api/v1/attendance/students/$studentId');
    return response.data as Map<String, dynamic>;
  }

  // Academics & Report Cards
  Future<List<dynamic>> getExams({String? academicYearId}) async {
    final response = await dio.get('/api/v1/exams', queryParameters: {
      if (academicYearId != null) 'academicYearId': academicYearId,
    });
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> createExam(Map<String, dynamic> payload) async {
    final response = await dio.post('/api/v1/exams', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> addExamSubject(
      String examId, Map<String, dynamic> payload) async {
    final response =
        await dio.post('/api/v1/exams/$examId/subjects', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> updateExamSubject(
    String examId,
    String examSubjectId,
    Map<String, dynamic> payload,
  ) async {
    final response = await dio
        .put('/api/v1/exams/$examId/subjects/$examSubjectId', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<void> deleteExamSubject(String examId, String examSubjectId) async {
    await dio.delete('/api/v1/exams/$examId/subjects/$examSubjectId');
  }

  Future<Map<String, dynamic>> getMarkSheet(
      {required String examSubjectId, required String sectionId}) async {
    final response = await dio.get('/api/v1/mark-sheets', queryParameters: {
      'examSubjectId': examSubjectId,
      'sectionId': sectionId,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> updateMarkSheetEntries({
    required String markSheetId,
    required List<Map<String, dynamic>> entries,
  }) async {
    final response = await dio.put('/api/v1/mark-sheets/$markSheetId/entries',
        data: {'entries': entries});
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> submitMarkSheet(String markSheetId) async {
    final response = await dio.post('/api/v1/mark-sheets/$markSheetId/submit');
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> approveMarkSheet(String markSheetId) async {
    final response = await dio.post('/api/v1/mark-sheets/$markSheetId/approve');
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> publishMarkSheet(String markSheetId) async {
    final response = await dio.post('/api/v1/mark-sheets/$markSheetId/publish');
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> reopenMarkSheet({
    required String markSheetId,
    required String reason,
  }) async {
    final response = await dio.post('/api/v1/mark-sheets/$markSheetId/reopen',
        data: {'reason': reason});
    return response.data as Map<String, dynamic>;
  }

  Future<List<dynamic>> getReportCards(String studentId) async {
    final response = await dio
        .get('/api/v1/report-cards', queryParameters: {'studentId': studentId});
    return response.data as List<dynamic>;
  }

  // Timetable & Teacher Substitution
  Future<List<dynamic>> getSectionTimetable(String sectionId) async {
    final response =
        await dio.get('/api/v1/academics/timetable/sections/$sectionId');
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> upsertTimetableSlot(
      Map<String, dynamic> payload) async {
    final response =
        await dio.post('/api/v1/academics/timetable/slots', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<void> deleteTimetableSlot(String slotId) async {
    await dio.delete('/api/v1/academics/timetable/slots/$slotId');
  }

  Future<List<dynamic>> getTimetableSchedules() async {
    final response = await dio.get('/api/v1/academics/timetable/schedules');
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> upsertTimetableSchedule(
      Map<String, dynamic> payload) async {
    final response =
        await dio.post('/api/v1/academics/timetable/schedules', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> activateTimetableSchedule(
      String scheduleId) async {
    final response = await dio
        .post('/api/v1/academics/timetable/schedules/$scheduleId/activate');
    return response.data as Map<String, dynamic>;
  }

  Future<void> deleteTimetableSchedule(String scheduleId) async {
    await dio.delete('/api/v1/academics/timetable/schedules/$scheduleId');
  }

  Future<List<dynamic>> getTeacherSchedule(String staffId,
      {int? dayOfWeek}) async {
    final response = await dio
        .get('/api/v1/academics/timetable/teachers/$staffId', queryParameters: {
      if (dayOfWeek != null) 'dayOfWeek': dayOfWeek,
    });
    return response.data as List<dynamic>;
  }

  Future<List<dynamic>> getAvailableSubstitutes({
    required String date,
    required int periodNumber,
    required String sectionId,
  }) async {
    final response = await dio.get(
        '/api/v1/academics/timetable/substitutes/available',
        queryParameters: {
          'date': date,
          'periodNumber': periodNumber,
          'sectionId': sectionId,
        });
    return response.data as List<dynamic>;
  }

  Future<List<dynamic>> getSubstitutions(
      {String? date, String? sectionId, String? staffId}) async {
    final response = await dio
        .get('/api/v1/academics/timetable/substitutions', queryParameters: {
      if (date != null) 'date': date,
      if (sectionId != null) 'sectionId': sectionId,
      if (staffId != null) 'staffId': staffId,
    });
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> assignTeacherSubstitution(
      Map<String, dynamic> payload) async {
    final response = await dio.post('/api/v1/academics/timetable/substitutions',
        data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<void> cancelTeacherSubstitution(String substitutionId) async {
    await dio.post(
        '/api/v1/academics/timetable/substitutions/$substitutionId/cancel');
  }

  // Messaging & Inbox
  Future<List<dynamic>> getInbox({int page = 1, int pageSize = 50}) async {
    final response = await dio.get('/api/v1/inbox',
        queryParameters: {'page': page, 'pageSize': pageSize});
    return response.data as List<dynamic>;
  }

  Future<int> getUnreadNotificationCount() async {
    final response = await dio.get('/api/v1/inbox/unread-count');
    final data = response.data as Map<String, dynamic>;
    return (data['unreadCount'] as num?)?.toInt() ?? 0;
  }

  Future<Map<String, dynamic>> sendNotification(
      Map<String, dynamic> payload) async {
    final response = await dio.post('/api/v1/notifications', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<void> markNotificationRead(String deliveryId) async {
    await dio.post('/api/v1/notifications/$deliveryId/read');
  }

  Future<void> markAllNotificationsRead() async {
    await dio.post('/api/v1/inbox/read-all');
  }

  Future<void> acknowledgeDelivery(String deliveryId) async {
    await dio.post('/api/v1/deliveries/$deliveryId/ack', data: {
      'timestamp': DateTime.now().toUtc().toIso8601String(),
    });
  }

  Future<void> submitDeliveryAction(
      String deliveryId, String actionResponse) async {
    await dio.post('/api/v1/deliveries/$deliveryId/action', data: {
      'response': actionResponse,
    });
  }

  Future<void> registerDeviceToken({
    required String token,
    required String platform,
    String? deviceName,
  }) async {
    await dio.post('/api/v1/devices/register', data: {
      'token': token,
      'platform': platform,
      if (deviceName != null) 'deviceName': deviceName,
    });
  }

  Future<void> unregisterDeviceToken(String token) async {
    await dio.post('/api/v1/devices/unregister', data: {'token': token});
  }

  // Dashboard & School Settings
  Future<Map<String, dynamic>> getAdminDashboard({String? date}) async {
    final response = await dio.get('/api/v1/dashboard/admin', queryParameters: {
      if (date != null) 'date': date,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<List<dynamic>> getAttendanceTrend({int days = 6}) async {
    final response = await dio.get('/api/v1/dashboard/attendance-trend', queryParameters: {
      'days': days,
    });
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> getSchoolSettings() async {
    final response = await dio.get('/api/v1/schools/current/settings');
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> updateSchoolSettings(
      Map<String, dynamic> payload) async {
    final response =
        await dio.put('/api/v1/schools/current/settings', data: payload);
    return response.data as Map<String, dynamic>;
  }

  // Digital Homework & Daily Class Diary (HW-001 to HW-004)
  Future<List<dynamic>> getHomework({
    String? sectionId,
    String? subjectId,
    String? fromDate,
    String? toDate,
  }) async {
    final response = await dio.get('/api/v1/homework', queryParameters: {
      if (sectionId != null) 'sectionId': sectionId,
      if (subjectId != null) 'subjectId': subjectId,
      if (fromDate != null) 'fromDate': fromDate,
      if (toDate != null) 'toDate': toDate,
    });
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> publishHomework(
      Map<String, dynamic> payload) async {
    final response = await dio.post('/api/v1/homework', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> uploadHomeworkAttachment(
      List<int> bytes, String fileName) async {
    final formData = FormData.fromMap({
      'file': MultipartFile.fromBytes(bytes, filename: fileName),
    });
    final response = await dio.post(
      '/api/v1/homework/attachments',
      data: formData,
      options: Options(contentType: 'multipart/form-data'),
    );
    return response.data as Map<String, dynamic>;
  }

  Future<List<int>> downloadHomeworkAttachment(String url) async {
    final response = await dio.get<List<int>>(
      url,
      options: Options(responseType: ResponseType.bytes),
    );
    return response.data ?? <int>[];
  }

  Future<Map<String, dynamic>> markHomeworkCompletions(
    String homeworkId,
    List<Map<String, dynamic>> completions,
  ) async {
    final response =
        await dio.put('/api/v1/homework/$homeworkId/completions', data: {
      'completions': completions,
    });
    return response.data as Map<String, dynamic>;
  }

  // Student Leave Requests (LV-001 to LV-003)
  Future<List<dynamic>> getLeaveRequests({
    String? studentId,
    String? sectionId,
    String? status,
  }) async {
    final response =
        await dio.get('/api/v1/attendance/leave-requests', queryParameters: {
      if (studentId != null) 'studentId': studentId,
      if (sectionId != null) 'sectionId': sectionId,
      if (status != null) 'status': status,
    });
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> submitLeaveRequest(
      Map<String, dynamic> payload) async {
    final response =
        await dio.post('/api/v1/attendance/leave-requests', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> decideLeaveRequest(
    String leaveRequestId, {
    required bool isApproved,
    String? decisionNotes,
  }) async {
    final response = await dio.post(
        '/api/v1/attendance/leave-requests/$leaveRequestId/decision',
        data: {
          'isApproved': isApproved,
          if (decisionNotes != null) 'decisionNotes': decisionNotes,
        });
    return response.data as Map<String, dynamic>;
  }

  // Fees & UPI Payments (FEE-001 to FEE-008)
  Future<List<dynamic>> getFeeStructures({String? classRoomId}) async {
    final response = await dio.get('/api/v1/fees/structures', queryParameters: {
      if (classRoomId != null) 'classRoomId': classRoomId,
    });
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> createFeeStructure(
      Map<String, dynamic> payload) async {
    final response = await dio.post('/api/v1/fees/structures', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> updateFeeStructure(
      String id, Map<String, dynamic> payload) async {
    final response =
        await dio.put('/api/v1/fees/structures/$id', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<void> deleteFeeStructure(String id) async {
    await dio.delete('/api/v1/fees/structures/$id');
  }

  Future<List<dynamic>> publishFeeStructureToSection(
    String structureId,
    String sectionId, {
    double concession = 0,
  }) async {
    final response = await dio.post(
      '/api/v1/fees/structures/$structureId/publish-section/$sectionId',
      queryParameters: {if (concession > 0) 'concession': concession},
    );
    return response.data as List<dynamic>;
  }

  Future<List<dynamic>> publishFeeStructureToClass(
    String structureId, {
    double concession = 0,
  }) async {
    final response = await dio.post(
      '/api/v1/fees/structures/$structureId/publish-class',
      queryParameters: {if (concession > 0) 'concession': concession},
    );
    return response.data as List<dynamic>;
  }

  Future<List<dynamic>> getFeeInvoices({
    String? studentId,
    String? status,
    String? className,
    String? termName,
    String? searchTerm,
  }) async {
    final response = await dio.get('/api/v1/fees/invoices', queryParameters: {
      if (studentId != null) 'studentId': studentId,
      if (status != null) 'status': status,
      if (className != null) 'className': className,
      if (termName != null) 'termName': termName,
      if (searchTerm != null) 'searchTerm': searchTerm,
    });
    return response.data as List<dynamic>;
  }

  Future<List<dynamic>> getClassFeeSummaries({String? termName}) async {
    final response =
        await dio.get('/api/v1/fees/analytics/classes', queryParameters: {
      if (termName != null) 'termName': termName,
    });
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> getFeeSummary() async {
    final response = await dio.get('/api/v1/fees/summary');
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> createFeeInvoice(
      Map<String, dynamic> payload) async {
    final response = await dio.post('/api/v1/fees/invoices', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> initiateUpiPayment(String invoiceId,
      {double? amount}) async {
    final response =
        await dio.post('/api/v1/fees/invoices/$invoiceId/pay-intent', data: {
      if (amount != null) 'amount': amount,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> submitUpiUtr(
    String paymentId,
    String utrNumber, {
    String? notes,
  }) async {
    final response = await dio.post(
      '/api/v1/fees/payments/$paymentId/submit-utr',
      data: {
        'utrNumber': utrNumber,
        if (notes != null && notes.isNotEmpty) 'notes': notes,
      },
    );
    return response.data as Map<String, dynamic>;
  }

  Future<List<dynamic>> getPendingUpiVerifications({
    String? status,
    String? searchTerm,
  }) async {
    final response = await dio.get(
      '/api/v1/fees/payments/pending-verification',
      queryParameters: {
        if (status != null) 'status': status,
        if (searchTerm != null && searchTerm.isNotEmpty)
          'searchTerm': searchTerm,
      },
    );
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> verifyUpiPayment(
    String paymentId, {
    required bool approved,
    String? rejectionReason,
  }) async {
    final response = await dio.post(
      '/api/v1/fees/payments/$paymentId/verify',
      data: {
        'approved': approved,
        if (rejectionReason != null && rejectionReason.isNotEmpty)
          'rejectionReason': rejectionReason,
      },
    );
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> recordOfflineFeePayment(
      String invoiceId, Map<String, dynamic> payload) async {
    final response = await dio
        .post('/api/v1/fees/invoices/$invoiceId/record-offline', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> confirmDevUpiPayment({
    required String tenantId,
    required String merchantTransactionRef,
    required double amount,
  }) async {
    final response = await dio.post('/api/v1/dev/fees/confirm-upi', data: {
      'tenantId': tenantId,
      'merchantTransactionRef': merchantTransactionRef,
      'amount': amount,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> dispatchFeeReminders({int daysAhead = 3}) async {
    final response = await dio.post('/api/v1/fees/reminders/dispatch',
        queryParameters: {'daysAhead': daysAhead});
    return response.data as Map<String, dynamic>;
  }

  String feeReceiptDownloadUrl(String paymentId, {String lang = 'en'}) =>
      '${dio.options.baseUrl}/api/v1/fees/payments/$paymentId/receipt?lang=$lang';

  Future<List<int>> downloadFeeReceiptPdf(String paymentId,
      {String lang = 'en'}) async {
    final response = await dio.get<List<int>>(
      '/api/v1/fees/payments/$paymentId/receipt',
      queryParameters: {'lang': lang},
      options: Options(responseType: ResponseType.bytes),
    );
    return response.data ?? <int>[];
  }

  Future<Map<String, dynamic>> applyOverdueLateFees({String? asOfDate}) async {
    final response = await dio.post(
      '/api/v1/fees/invoices/apply-late-fees',
      queryParameters: {if (asOfDate != null) 'asOfDate': asOfDate},
    );
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> getStudentFeeCredit(String studentId) async {
    final response = await dio.get('/api/v1/fees/credits/$studentId');
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> recordAdvanceFee(
      Map<String, dynamic> payload) async {
    final response = await dio.post('/api/v1/fees/credits', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> applyStudentCreditToInvoice(
    String invoiceId, {
    double? amount,
    String? notes,
  }) async {
    final response =
        await dio.post('/api/v1/fees/invoices/$invoiceId/apply-credit', data: {
      if (amount != null) 'amount': amount,
      if (notes != null) 'notes': notes,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>?> getActiveCashCounterSession() async {
    final response = await dio.get('/api/v1/fees/counter-sessions/active');
    if (response.data == null || response.data == '') return null;
    return response.data as Map<String, dynamic>;
  }

  Future<List<dynamic>> getCashCounterSessions({int limit = 30}) async {
    final response = await dio.get('/api/v1/fees/counter-sessions',
        queryParameters: {'limit': limit});
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> openCashCounterSession({
    required double openingCashAmount,
    String? openedByName,
    String? notes,
  }) async {
    final response =
        await dio.post('/api/v1/fees/counter-sessions/open', data: {
      'openingCashAmount': openingCashAmount,
      if (openedByName != null) 'openedByName': openedByName,
      if (notes != null) 'notes': notes,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> closeCashCounterSession(
    String sessionId, {
    required double declaredCashAmount,
    String? notes,
  }) async {
    final response =
        await dio.post('/api/v1/fees/counter-sessions/$sessionId/close', data: {
      'declaredCashAmount': declaredCashAmount,
      if (notes != null) 'notes': notes,
    });
    return response.data as Map<String, dynamic>;
  }

  // Exam Admit Cards (Hall Tickets) & Student ID Cards
  Future<List<dynamic>> getAdmitCardData({
    required String examId,
    required String sectionId,
    String? studentId,
  }) async {
    final response =
        await dio.get('/api/v1/academics/admit-cards/data', queryParameters: {
      'examId': examId,
      'sectionId': sectionId,
      if (studentId != null) 'studentId': studentId,
    });
    return response.data as List<dynamic>;
  }

  String getAdmitCardDownloadUrl({
    required String examId,
    required String sectionId,
    String? studentId,
    String lang = 'en',
  }) {
    final query =
        StringBuffer('examId=$examId&sectionId=$sectionId&lang=$lang');
    if (studentId != null) query.write('&studentId=$studentId');
    return '${dio.options.baseUrl}/api/v1/academics/admit-cards/download?$query';
  }

  Future<List<dynamic>> getStudentIdCardsData({
    required String sectionId,
    String? studentId,
  }) async {
    final response =
        await dio.get('/api/v1/academics/id-cards/data', queryParameters: {
      'sectionId': sectionId,
      if (studentId != null) 'studentId': studentId,
    });
    return response.data as List<dynamic>;
  }

  String getStudentIdCardDownloadUrl({
    required String sectionId,
    String? studentId,
  }) {
    final query = StringBuffer('sectionId=$sectionId');
    if (studentId != null) query.write('&studentId=$studentId');
    return '${dio.options.baseUrl}/api/v1/academics/id-cards/download?$query';
  }

  Future<List<int>> downloadAdmitCardPdf({
    required String examId,
    required String sectionId,
    String? studentId,
    String lang = 'en',
  }) async {
    final response = await dio.get<List<int>>(
      '/api/v1/academics/admit-cards/download',
      queryParameters: {
        'examId': examId,
        'sectionId': sectionId,
        'lang': lang,
        if (studentId != null) 'studentId': studentId,
      },
      options: Options(responseType: ResponseType.bytes),
    );
    return response.data ?? <int>[];
  }

  Future<List<int>> downloadStudentIdCardPdf({
    required String sectionId,
    String? studentId,
  }) async {
    final response = await dio.get<List<int>>(
      '/api/v1/academics/id-cards/download',
      queryParameters: {
        'sectionId': sectionId,
        if (studentId != null) 'studentId': studentId,
      },
      options: Options(responseType: ResponseType.bytes),
    );
    return response.data ?? <int>[];
  }

  Future<List<dynamic>> getSectionReportCardData({
    required String examId,
    required String sectionId,
    String? studentId,
  }) async {
    final response =
        await dio.get('/api/v1/report-cards/data', queryParameters: {
      'examId': examId,
      'sectionId': sectionId,
      if (studentId != null) 'studentId': studentId,
    });
    return response.data as List<dynamic>;
  }

  Future<List<int>> downloadSectionReportCardPdf({
    required String examId,
    required String sectionId,
    String? studentId,
    String lang = 'en',
  }) async {
    final response = await dio.get<List<int>>(
      '/api/v1/report-cards/download-pdf',
      queryParameters: {
        'examId': examId,
        'sectionId': sectionId,
        'lang': lang,
        if (studentId != null) 'studentId': studentId,
      },
      options: Options(responseType: ResponseType.bytes),
    );
    return response.data ?? <int>[];
  }

  Future<List<dynamic>> generateAndPublishReportCards({
    required String examId,
    required String sectionId,
    String lang = 'en',
  }) async {
    final response = await dio.post(
      '/api/v1/report-cards/generate',
      data: {
        'examId': examId,
        'sectionId': sectionId,
        'language': lang,
      },
    );
    return response.data as List<dynamic>;
  }

  // Principal Financial Growth & School Expenses
  Future<Map<String, dynamic>> getFinancialGrowth(
      {String period = '6m'}) async {
    final response =
        await dio.get('/api/v1/dashboard/financial-growth', queryParameters: {
      'period': period,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<List<dynamic>> getSchoolExpenses({
    String? fromDate,
    String? toDate,
    String? category,
    bool includeVoided = false,
  }) async {
    final response =
        await dio.get('/api/v1/dashboard/expenses', queryParameters: {
      if (fromDate != null) 'fromDate': fromDate,
      if (toDate != null) 'toDate': toDate,
      if (category != null) 'category': category,
      if (includeVoided) 'includeVoided': true,
    });
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> recordSchoolExpense({
    required String title,
    required String category,
    required double amount,
    required String expenseDate,
    required String paymentMode,
    String? vendorName,
    String? referenceNumber,
    String? notes,
  }) async {
    final response = await dio.post('/api/v1/dashboard/expenses', data: {
      'title': title,
      'category': category,
      'amount': amount,
      'expenseDate': expenseDate,
      'paymentMode': paymentMode,
      if (vendorName != null && vendorName.isNotEmpty) 'vendorName': vendorName,
      if (referenceNumber != null && referenceNumber.isNotEmpty)
        'referenceNumber': referenceNumber,
      if (notes != null && notes.isNotEmpty) 'notes': notes,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<void> voidSchoolExpense(String expenseId, {String? reason}) async {
    await dio.post('/api/v1/dashboard/expenses/$expenseId/void', data: {
      if (reason != null && reason.isNotEmpty) 'reason': reason,
    });
  }

  // Staff Geofenced Attendance & Leave
  Future<Map<String, dynamic>> getStaffAttendanceSettings() async {
    final response =
        await dio.get('/api/v1/schools/current/settings/staff-attendance');
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> updateStaffAttendanceSettings(
      Map<String, dynamic> payload) async {
    final response = await dio.put(
        '/api/v1/schools/current/settings/staff-attendance',
        data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>?> getMyStaffAttendanceToday() async {
    final response = await dio.get('/api/v1/staff-attendance/my/today');
    final data = response.data;
    if (data is Map<String, dynamic>) return data;
    return null;
  }

  Future<List<dynamic>> getMyStaffAttendanceHistory(
      {int? year, int? month}) async {
    final response =
        await dio.get('/api/v1/staff-attendance/my/history', queryParameters: {
      if (year != null) 'year': year,
      if (month != null) 'month': month,
    });
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> staffCheckIn(
      Map<String, dynamic> payload) async {
    final response =
        await dio.post('/api/v1/staff-attendance/check-in', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> staffCheckOut(
      Map<String, dynamic> payload) async {
    final response =
        await dio.post('/api/v1/staff-attendance/check-out', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> submitStaffOverrideRequest(
      Map<String, dynamic> payload) async {
    final response =
        await dio.post('/api/v1/staff-attendance/overrides', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<List<dynamic>> getStaffOverrideRequests({String? status}) async {
    final response =
        await dio.get('/api/v1/staff-attendance/overrides', queryParameters: {
      if (status != null) 'status': status,
    });
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> decideStaffOverrideRequest(
    String id, {
    required bool approve,
    String? approvedStatus,
    String? notes,
  }) async {
    final response =
        await dio.post('/api/v1/staff-attendance/overrides/$id/decide', data: {
      'approve': approve,
      if (approvedStatus != null) 'approvedStatus': approvedStatus,
      if (notes != null) 'notes': notes,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> getDailyStaffPresenceBoard(
      {String? date}) async {
    final response =
        await dio.get('/api/v1/staff-attendance/board', queryParameters: {
      if (date != null) 'date': date,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> manualMarkStaffAttendance(
      Map<String, dynamic> payload) async {
    final response =
        await dio.post('/api/v1/staff-attendance/manual', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<List<dynamic>> getStaffLeaveRequests(
      {String? status, bool onlyMine = false}) async {
    final response =
        await dio.get('/api/v1/staff-attendance/leaves', queryParameters: {
      if (status != null) 'status': status,
      'onlyMine': onlyMine,
    });
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> submitStaffLeave(
      Map<String, dynamic> payload) async {
    final response =
        await dio.post('/api/v1/staff-attendance/leaves', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> decideStaffLeave(String id,
      {required bool isApproved, String? notes}) async {
    final response =
        await dio.post('/api/v1/staff-attendance/leaves/$id/decide', data: {
      'isApproved': isApproved,
      if (notes != null) 'decisionNotes': notes,
    });
    return response.data as Map<String, dynamic>;
  }

  // Payroll
  Future<List<dynamic>> getSalaryStructures() async {
    final response = await dio.get('/api/v1/payroll/salary-structures');
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> upsertSalaryStructure(
      Map<String, dynamic> payload) async {
    final response =
        await dio.put('/api/v1/payroll/salary-structures', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<List<dynamic>> getPayrollRuns() async {
    final response = await dio.get('/api/v1/payroll/runs');
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> generatePayrollRun(int year, int month) async {
    final response = await dio.post('/api/v1/payroll/runs/generate', data: {
      'year': year,
      'month': month,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> getPayrollRunDetail(String runId) async {
    final response = await dio.get('/api/v1/payroll/runs/$runId');
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> adjustPayrollLineItem(
    String runId,
    String itemId, {
    required double adjustment,
    required String reason,
  }) async {
    final response = await dio
        .post('/api/v1/payroll/runs/$runId/items/$itemId/adjust', data: {
      'adjustment': adjustment,
      'reason': reason,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> finalizePayrollRun(String runId) async {
    final response = await dio.post('/api/v1/payroll/runs/$runId/finalize');
    return response.data as Map<String, dynamic>;
  }

  String payrollCsvDownloadUrl(String runId) =>
      '${dio.options.baseUrl}/api/v1/payroll/runs/$runId/export/csv';

  Future<List<int>> downloadPayrollCsvBytes(String runId) async {
    final response = await dio.get<List<int>>(
      '/api/v1/payroll/runs/$runId/export/csv',
      options: Options(responseType: ResponseType.bytes),
    );
    return response.data ?? <int>[];
  }

  String staffPayslipDownloadUrl(String runId, String staffId,
          {String lang = 'en'}) =>
      '${dio.options.baseUrl}/api/v1/payroll/runs/$runId/payslip/$staffId?lang=$lang';

  Future<List<int>> downloadStaffPayslipPdfBytes(
    String runId,
    String staffId, {
    String lang = 'en',
  }) async {
    final response = await dio.get<List<int>>(
      '/api/v1/payroll/runs/$runId/payslip/$staffId',
      queryParameters: {'lang': lang},
      options: Options(responseType: ResponseType.bytes),
    );
    return response.data ?? <int>[];
  }

  Future<List<int>> downloadImportTemplateBytes(String type) async {
    final response = await dio.get<List<int>>(
      '/api/v1/schools/current/imports/templates/$type',
      options: Options(responseType: ResponseType.bytes),
    );
    return response.data ?? <int>[];
  }

  Future<Map<String, dynamic>> uploadCsvImport({
    required String type,
    required String fileName,
    required List<int> bytes,
    bool isDryRun = true,
    String? targetSchoolId,
  }) async {
    final formData = FormData.fromMap({
      'file': MultipartFile.fromBytes(bytes, filename: fileName),
    });
    final basePath = (targetSchoolId != null && targetSchoolId.isNotEmpty)
        ? '/api/v1/platform/schools/$targetSchoolId/imports'
        : '/api/v1/schools/current/imports';
    final response = await dio.post(
      '$basePath/upload',
      queryParameters: {
        'type': type,
        'isDryRun': isDryRun,
      },
      data: formData,
      options: Options(
        sendTimeout: const Duration(minutes: 2),
        receiveTimeout: const Duration(minutes: 3),
      ),
    );
    return Map<String, dynamic>.from(response.data as Map);
  }

  Future<Map<String, dynamic>> commitCsvImport(
    String importJobId, {
    String? targetSchoolId,
  }) async {
    final basePath = (targetSchoolId != null && targetSchoolId.isNotEmpty)
        ? '/api/v1/platform/schools/$targetSchoolId/imports'
        : '/api/v1/schools/current/imports';
    final response = await dio.post(
      '$basePath/$importJobId/commit',
      options: Options(receiveTimeout: const Duration(minutes: 3)),
    );
    return Map<String, dynamic>.from(response.data as Map);
  }

  // Session-End Closeout, Promotions & Rollover
  Future<Map<String, dynamic>> getSessionReadiness(
      String academicYearId) async {
    final response =
        await dio.get('/api/v1/academics/session/readiness', queryParameters: {
      'academicYearId': academicYearId,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<List<dynamic>> getClassAnnualSummary(
      String academicYearId, String sectionId) async {
    final response = await dio
        .get('/api/v1/academics/session/annual-summary', queryParameters: {
      'academicYearId': academicYearId,
      'sectionId': sectionId,
    });
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> bulkPublishSessionReportCards({
    required String examId,
    required List<String> sectionIds,
    String language = 'en',
  }) async {
    final response =
        await dio.post('/api/v1/academics/session/report-cards/bulk', data: {
      'examId': examId,
      'sectionIds': sectionIds,
      'language': language,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> cloneTimetableToYear({
    required String sourceAcademicYearId,
    required String targetAcademicYearId,
  }) async {
    final response =
        await dio.post('/api/v1/academics/session/timetable/clone', data: {
      'sourceAcademicYearId': sourceAcademicYearId,
      'targetAcademicYearId': targetAcademicYearId,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> rolloverStaffLeaveBalances({
    required int sourceYear,
    required int targetYear,
  }) async {
    final response = await dio
        .post('/api/v1/staff-attendance/leave-balances/rollover', data: {
      'sourceYear': sourceYear,
      'targetYear': targetYear,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> previewSectionPromotion(
      Map<String, dynamic> payload) async {
    final response =
        await dio.post('/api/v1/records/promotions/preview', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> updatePromotionBatchDecisions(
    String batchId,
    List<Map<String, dynamic>> decisions,
  ) async {
    final response = await dio
        .put('/api/v1/records/promotions/$batchId/decisions', data: decisions);
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> executePromotionBatch(
    String batchId, {
    bool blockOnPendingFeeDues = false,
  }) async {
    final response = await dio.post(
      '/api/v1/records/promotions/$batchId/execute',
      queryParameters: {'blockOnPendingFeeDues': blockOnPendingFeeDues},
    );
    return response.data as Map<String, dynamic>;
  }

  String studentTcDownloadUrl(
    String studentId, {
    String? className,
    String reason = 'Course Completed',
    String lang = 'en',
  }) {
    final query =
        StringBuffer('reason=${Uri.encodeQueryComponent(reason)}&lang=$lang');
    if (className != null)
      query.write('&className=${Uri.encodeQueryComponent(className)}');
    return '${dio.options.baseUrl}/api/v1/students/$studentId/tc?$query';
  }

  Future<List<int>> downloadStudentBonafidePdf(
    String studentId, {
    String? className,
    String academicYear = '2026-27',
    String purpose = 'General Verification',
    String lang = 'en',
  }) async {
    final response = await dio.get<List<int>>(
      '/api/v1/students/$studentId/bonafide',
      queryParameters: {
        if (className != null) 'className': className,
        'academicYear': academicYear,
        'purpose': purpose,
        'lang': lang,
      },
      options: Options(responseType: ResponseType.bytes),
    );
    return response.data ?? <int>[];
  }

  Future<List<int>> exportUdiseStudentsCsv({
    String? classRoomId,
    bool includeInactive = false,
  }) async {
    final response = await dio.get<List<int>>(
      '/api/v1/students/udise-export',
      queryParameters: {
        if (classRoomId != null) 'classRoomId': classRoomId,
        if (includeInactive) 'includeInactive': true,
      },
      options: Options(responseType: ResponseType.bytes),
    );
    return response.data ?? <int>[];
  }

  String? resolveMediaUrl(String? url) {
    if (url == null || url.trim().isEmpty) return null;
    if (url.startsWith('http://') || url.startsWith('https://')) return url;
    final base = dio.options.baseUrl.endsWith('/')
        ? dio.options.baseUrl.substring(0, dio.options.baseUrl.length - 1)
        : dio.options.baseUrl;
    return url.startsWith('/') ? '$base$url' : '$base/$url';
  }

  Future<String> uploadProfilePhoto(List<int> bytes, String fileName) async {
    final formData = FormData.fromMap({
      'file': MultipartFile.fromBytes(bytes, filename: fileName),
    });
    final response =
        await dio.post('/api/v1/records/photos/upload', data: formData);
    return (response.data as Map<String, dynamic>)['url'] as String;
  }

  Future<String> updateStudentPhoto(String studentId, String photoUrl) async {
    final response = await dio
        .put('/api/v1/students/$studentId/photo', data: {'photoUrl': photoUrl});
    return (response.data as Map<String, dynamic>)['photoUrl'] as String;
  }

  // School Events & Holiday Calendar
  Future<List<dynamic>> getSchoolCalendar(
      {required int year, int? month}) async {
    final response = await dio.get('/api/v1/calendar', queryParameters: {
      'year': year,
      if (month != null) 'month': month,
    });
    return response.data as List<dynamic>;
  }

  Future<Map<String, dynamic>> createSchoolEvent(
      Map<String, dynamic> payload) async {
    final response = await dio.post('/api/v1/calendar/events', data: payload);
    return response.data as Map<String, dynamic>;
  }

  Future<void> deleteSchoolEvent(String eventId) async {
    await dio.delete('/api/v1/calendar/events/$eventId');
  }

  Future<Map<String, dynamic>> upsertSchoolHoliday({
    required String date,
    required String name,
    bool isPaidHoliday = true,
  }) async {
    final response = await dio.post('/api/v1/staff-attendance/holidays', data: {
      'date': date,
      'name': name,
      'isPaidHoliday': isPaidHoliday,
    });
    return response.data as Map<String, dynamic>;
  }

  Future<String> updateStaffPhoto(String staffId, String photoUrl) async {
    final response = await dio
        .put('/api/v1/staff/$staffId/photo', data: {'photoUrl': photoUrl});
    return (response.data as Map<String, dynamic>)['photoUrl'] as String;
  }

  // Official School & Staff Digital Signatures
  Future<Map<String, dynamic>> getSchoolSignatures() async {
    final response = await dio.get('/api/v1/schools/current/signatures');
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> uploadSchoolSignature(
    String role,
    List<int> bytes,
    String fileName, {
    String? signatoryName,
  }) async {
    final formData = FormData.fromMap({
      'file': MultipartFile.fromBytes(bytes, filename: fileName),
      if (signatoryName != null && signatoryName.trim().isNotEmpty)
        'signatoryName': signatoryName.trim(),
    });
    final response = await dio.post(
      '/api/v1/schools/current/signatures/$role',
      data: formData,
    );
    return response.data as Map<String, dynamic>;
  }

  Future<List<int>> getSchoolSignatureImageBytes(String role) async {
    final response = await dio.get<List<int>>(
      '/api/v1/schools/current/signatures/$role/image',
      options: Options(responseType: ResponseType.bytes),
    );
    return response.data ?? <int>[];
  }

  Future<Map<String, dynamic>> deleteSchoolSignature(String role) async {
    final response =
        await dio.delete('/api/v1/schools/current/signatures/$role');
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> getMyStaffSignature() async {
    final response = await dio.get('/api/v1/staff/me/signature');
    return response.data as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> uploadMyStaffSignature(
    List<int> bytes,
    String fileName,
  ) async {
    final formData = FormData.fromMap({
      'file': MultipartFile.fromBytes(bytes, filename: fileName),
    });
    final response =
        await dio.post('/api/v1/staff/me/signature', data: formData);
    return response.data as Map<String, dynamic>;
  }

  Future<void> deleteMyStaffSignature() async {
    await dio.delete('/api/v1/staff/me/signature');
  }

  Future<Map<String, dynamic>> uploadStaffSignature(
    String staffId,
    List<int> bytes,
    String fileName,
  ) async {
    final formData = FormData.fromMap({
      'file': MultipartFile.fromBytes(bytes, filename: fileName),
    });
    final response =
        await dio.post('/api/v1/staff/$staffId/signature', data: formData);
    return response.data as Map<String, dynamic>;
  }

  Future<List<int>> getStaffSignatureImageBytes(String staffId) async {
    final response = await dio.get<List<int>>(
      '/api/v1/staff/$staffId/signature/image',
      options: Options(responseType: ResponseType.bytes),
    );
    return response.data ?? <int>[];
  }

  Future<void> deleteStaffSignature(String staffId) async {
    await dio.delete('/api/v1/staff/$staffId/signature');
  }

  // Parent Concerns & Grievance Workflow
  Future<Map<String, dynamic>> createConcern(Map<String, dynamic> payload) async {
    final response = await dio.post('/api/v1/concerns', data: payload);
    return Map<String, dynamic>.from(response.data as Map);
  }

  Future<List<Map<String, dynamic>>> getMyConcerns({String? status}) async {
    final response = await dio.get(
      '/api/v1/concerns/mine',
      queryParameters: {
        if (status != null && status.isNotEmpty) 'status': status,
      },
    );
    return (response.data as List<dynamic>)
        .map((e) => Map<String, dynamic>.from(e as Map))
        .toList();
  }

  Future<List<Map<String, dynamic>>> getAssignedConcerns({
    String? status,
    String? category,
    bool? escalatedOnly,
    bool? callbackRequestedOnly,
  }) async {
    final response = await dio.get(
      '/api/v1/concerns',
      queryParameters: {
        if (status != null && status.isNotEmpty) 'status': status,
        if (category != null && category.isNotEmpty) 'category': category,
        if (escalatedOnly == true) 'escalatedOnly': true,
        if (callbackRequestedOnly == true) 'callbackRequestedOnly': true,
      },
    );
    return (response.data as List<dynamic>)
        .map((e) => Map<String, dynamic>.from(e as Map))
        .toList();
  }

  Future<Map<String, dynamic>> getConcernDetail(String id) async {
    final response = await dio.get('/api/v1/concerns/$id');
    return Map<String, dynamic>.from(response.data as Map);
  }

  Future<Map<String, dynamic>> addConcernMessage(
    String id,
    Map<String, dynamic> payload,
  ) async {
    final response = await dio.post('/api/v1/concerns/$id/messages', data: payload);
    return Map<String, dynamic>.from(response.data as Map);
  }

  Future<Map<String, dynamic>> escalateConcern(String id, String reason) async {
    final response = await dio.post(
      '/api/v1/concerns/$id/escalate',
      data: {'reason': reason},
    );
    return Map<String, dynamic>.from(response.data as Map);
  }

  Future<Map<String, dynamic>> updateConcernStatus(
    String id,
    String status, {
    String? note,
  }) async {
    final response = await dio.patch(
      '/api/v1/concerns/$id/status',
      data: {
        'status': status,
        if (note != null && note.isNotEmpty) 'note': note,
      },
    );
    return Map<String, dynamic>.from(response.data as Map);
  }

  Future<Map<String, dynamic>> scheduleConcernCallback(
    String id,
    Map<String, dynamic> payload,
  ) async {
    final response = await dio.post('/api/v1/concerns/$id/callback', data: payload);
    return Map<String, dynamic>.from(response.data as Map);
  }

  Future<Map<String, dynamic>> uploadConcernAttachment(
    List<int> bytes,
    String fileName,
  ) async {
    final formData = FormData.fromMap({
      'file': MultipartFile.fromBytes(bytes, filename: fileName),
    });
    final response = await dio.post('/api/v1/concerns/attachments', data: formData);
    return Map<String, dynamic>.from(response.data as Map);
  }
}
