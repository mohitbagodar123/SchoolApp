import 'package:design_system/design_system.dart';
import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:l10n/l10n.dart';
import 'core/router/app_router.dart';

class VidyalayaApp extends StatelessWidget {
  final bool isAuthenticated;

  const VidyalayaApp({super.key, this.isAuthenticated = false});

  @override
  Widget build(BuildContext context) {
    final router = AppRouter.createRouter(isAuthenticated: isAuthenticated);

    return MaterialApp.router(
      title: 'Vidyalaya',
      theme: AppTheme.lightTheme,
      debugShowCheckedModeBanner: false,
      routerConfig: router,
      supportedLocales: const [
        Locale('en', 'US'),
        Locale('hi', 'IN'),
      ],
      localizationsDelegates: const [
        GlobalMaterialLocalizations.delegate,
        GlobalWidgetsLocalizations.delegate,
        GlobalCupertinoLocalizations.delegate,
      ],
    );
  }
}
