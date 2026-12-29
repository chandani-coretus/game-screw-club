// Screw Club - light / medium / heavy taps on iPhone (Taptic Engine).
// Called from HapticsService.cs. Safe on devices without haptics (nothing happens).

#import <UIKit/UIKit.h>

extern "C" void ScrewClub_Haptic(int style)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        UIImpactFeedbackStyle s = UIImpactFeedbackStyleLight;
        if (style == 1) s = UIImpactFeedbackStyleMedium;
        else if (style >= 2) s = UIImpactFeedbackStyleHeavy;
        UIImpactFeedbackGenerator *g = [[UIImpactFeedbackGenerator alloc] initWithStyle:s];
        [g prepare];
        [g impactOccurred];
    });
}
