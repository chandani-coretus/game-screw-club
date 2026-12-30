// Screw Club - "Continue with Apple" and the secure web window used by "Continue with Google" on iPhone.
// Called from NativeSignIn.cs. Results go back to the GameObject "ScrewClubNativeSignIn" with UnitySendMessage
// (Unity delivers them on its main thread). Payloads are small JSON objects.

#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>
#import <AuthenticationServices/AuthenticationServices.h>

extern "C" void UnitySendMessage(const char* obj, const char* method, const char* msg);
extern UIViewController* UnityGetGLViewController();

static const char* kReceiver = "ScrewClubNativeSignIn";

static NSString* SCJson(NSDictionary* d)
{
    NSData* data = [NSJSONSerialization dataWithJSONObject:d options:0 error:nil];
    return data ? [[NSString alloc] initWithData:data encoding:NSUTF8StringEncoding] : @"{}";
}

static void SCSend(const char* method, NSDictionary* d)
{
    UnitySendMessage(kReceiver, method, [SCJson(d) UTF8String]);
}

static UIWindow* SCWindow()
{
    UIViewController* vc = UnityGetGLViewController();
    if (vc.view.window) return vc.view.window;
    for (UIWindow* w in [UIApplication sharedApplication].windows) if (w.isKeyWindow) return w;
    return [UIApplication sharedApplication].windows.firstObject;
}


@interface SCAuthDelegate : NSObject <ASAuthorizationControllerDelegate, ASAuthorizationControllerPresentationContextProviding, ASWebAuthenticationPresentationContextProviding>
@property (nonatomic, strong) ASAuthorizationController* appleController;
@property (nonatomic, strong) ASWebAuthenticationSession* webSession;
@end

@implementation SCAuthDelegate

- (ASPresentationAnchor)presentationAnchorForAuthorizationController:(ASAuthorizationController*)controller { return SCWindow(); }
- (ASPresentationAnchor)presentationAnchorForWebAuthenticationSession:(ASWebAuthenticationSession*)session { return SCWindow(); }

- (void)authorizationController:(ASAuthorizationController*)controller didCompleteWithAuthorization:(ASAuthorization*)authorization
{
    self.appleController = nil;
    if (![authorization.credential isKindOfClass:[ASAuthorizationAppleIDCredential class]])
    {
        SCSend("OnAppleResult", @{ @"error": @"unexpected_credential" });
        return;
    }
    ASAuthorizationAppleIDCredential* c = (ASAuthorizationAppleIDCredential*)authorization.credential;
    NSString* token = c.identityToken ? [[NSString alloc] initWithData:c.identityToken encoding:NSUTF8StringEncoding] : @"";
    NSString* code = c.authorizationCode ? [[NSString alloc] initWithData:c.authorizationCode encoding:NSUTF8StringEncoding] : @"";
    NSString* name = @"";
    if (c.fullName) // Apple sends the name only on the very first sign-in
        name = [NSPersonNameComponentsFormatter localizedStringFromPersonNameComponents:c.fullName
                                                                                  style:NSPersonNameComponentsFormatterStyleDefault options:0] ?: @"";
    SCSend("OnAppleResult", @{ @"identity_token": token ?: @"", @"authorization_code": code ?: @"", @"name": name, @"error": @"" });
}

- (void)authorizationController:(ASAuthorizationController*)controller didCompleteWithError:(NSError*)error
{
    self.appleController = nil;
    BOOL cancelled = error.code == ASAuthorizationErrorCanceled;
    SCSend("OnAppleResult", @{ @"error": cancelled ? @"cancelled" : (error.localizedDescription ?: @"failed") });
}

@end

static SCAuthDelegate* gDelegate = nil;

static SCAuthDelegate* SCDelegate()
{
    if (gDelegate == nil) gDelegate = [SCAuthDelegate new];
    return gDelegate;
}

extern "C" bool ScrewClub_AppleAvailable()
{
    if (@available(iOS 13.0, *)) return true;
    return false;
}

/// hashedNonce: lowercase hex SHA-256 of the server's raw nonce.
extern "C" void ScrewClub_AppleSignIn(const char* hashedNonce)
{
    NSString* nonce = hashedNonce ? [NSString stringWithUTF8String:hashedNonce] : @"";
    dispatch_async(dispatch_get_main_queue(), ^{
        if (@available(iOS 13.0, *))
        {
            ASAuthorizationAppleIDRequest* req = [[ASAuthorizationAppleIDProvider new] createRequest];
            req.requestedScopes = @[ ASAuthorizationScopeFullName, ASAuthorizationScopeEmail ];
            req.nonce = nonce;
            ASAuthorizationController* ctl = [[ASAuthorizationController alloc] initWithAuthorizationRequests:@[ req ]];
            ctl.delegate = SCDelegate();
            ctl.presentationContextProvider = SCDelegate();
            SCDelegate().appleController = ctl;
            [ctl performRequests];
        }
        else SCSend("OnAppleResult", @{ @"error": @"Sign in with Apple needs iOS 13 or later." });
    });
}

/// Opens url in a secure system web window and returns the final redirect URL (scheme callbackScheme).
extern "C" void ScrewClub_WebAuth(const char* url, const char* callbackScheme)
{
    NSString* u = [NSString stringWithUTF8String:url];
    NSString* scheme = [NSString stringWithUTF8String:callbackScheme];
    dispatch_async(dispatch_get_main_queue(), ^{
        if (@available(iOS 13.0, *))
        {
            ASWebAuthenticationSession* s = [[ASWebAuthenticationSession alloc] initWithURL:[NSURL URLWithString:u]
                callbackURLScheme:scheme completionHandler:^(NSURL* callbackURL, NSError* error) {
                    SCDelegate().webSession = nil;
                    if (callbackURL) SCSend("OnWebAuthResult", @{ @"url": callbackURL.absoluteString, @"error": @"" });
                    else
                    {
                        BOOL cancelled = error.code == ASWebAuthenticationSessionErrorCodeCanceledLogin;
                        SCSend("OnWebAuthResult", @{ @"url": @"", @"error": cancelled ? @"cancelled" : (error.localizedDescription ?: @"failed") });
                    }
                }];
            s.presentationContextProvider = SCDelegate();
            s.prefersEphemeralWebBrowserSession = NO;
            SCDelegate().webSession = s;
            if (![s start]) { SCDelegate().webSession = nil; SCSend("OnWebAuthResult", @{ @"url": @"", @"error": @"could_not_start" }); }
        }
        else SCSend("OnWebAuthResult", @{ @"url": @"", @"error": @"Needs iOS 13 or later." });
    });
}
