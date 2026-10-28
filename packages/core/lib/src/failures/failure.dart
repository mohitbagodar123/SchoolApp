sealed class Failure {
  final String message;
  final String? code;
  final StackTrace? stackTrace;

  const Failure(this.message, {this.code, this.stackTrace});

  @override
  String toString() => '$runtimeType: $message (${code ?? 'UNKNOWN'})';
}

class ServerFailure extends Failure {
  final int? statusCode;

  const ServerFailure(super.message, {super.code, super.stackTrace, this.statusCode});
}

class NetworkFailure extends Failure {
  const NetworkFailure([super.message = 'No network connection available', String? code])
      : super(code: code ?? 'OFFLINE');
}

class AuthFailure extends Failure {
  const AuthFailure(super.message, {super.code, super.stackTrace});
}

class CacheFailure extends Failure {
  const CacheFailure(super.message, {super.code, super.stackTrace});
}

class ValidationFailure extends Failure {
  final Map<String, String>? fieldErrors;

  const ValidationFailure(super.message, {super.code, this.fieldErrors, super.stackTrace});
}
