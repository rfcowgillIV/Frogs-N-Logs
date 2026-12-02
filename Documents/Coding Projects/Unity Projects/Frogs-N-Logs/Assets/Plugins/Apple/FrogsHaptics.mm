// FrogsHaptics (Nov 2026): controller rumble and haptics on iPhone, iPad, Apple TV and (Dec
// 2026, as FrogsHaptics.bundle) Mac, for
// Controllers.cs. Unity's Input System can't rumble there, so this uses Apple's Game
// Controller haptics (GCController.haptics + Core Haptics), which DualSense, DualShock 4,
// Xbox and other supported controllers have.
//
//   FrogsHapticsSupport()  1 if any connected controller has haptics, else 0
//   FrogsHapticsPlay(intensity, sharpness, seconds, detailed)
//       classic:  a steady buzz for that long
//       detailed: a crisp tap, then a buzz that fades away
//   FrogsHapticsStop()
//
// The Siri Remote isn't a gamepad and is skipped.
//
// The phone itself (iPhone only; iPads and Apple TV have no Taptic Engine), for
// PhoneVibration.cs:
//   FrogsPhoneHapticsSupport()  1 if this device can play haptics
//   FrogsPhoneHapticsPlay(intensity, sharpness, seconds)  a tap, plus a short fading buzz
//                                                         for longer moments
#import <Foundation/Foundation.h>
#import <GameController/GameController.h>
#import <CoreHaptics/CoreHaptics.h>

static NSMapTable *frogsEngines; // GCController (weak) -> CHHapticEngine

API_AVAILABLE(ios(14.0), tvos(14.0), macos(11.0))
static CHHapticEngine *FrogsEngineFor(GCController *c)
{
    if (c.extendedGamepad == nil || c.haptics == nil) return nil;
    if (frogsEngines == nil) frogsEngines = [NSMapTable weakToStrongObjectsMapTable];
    CHHapticEngine *engine = [frogsEngines objectForKey:c];
    if (engine == nil)
    {
        engine = [c.haptics createEngineWithLocality:GCHapticsLocalityDefault];
        if (engine == nil) return nil;
        engine.playsHapticsOnly = YES;
        __weak CHHapticEngine *weakEngine = engine;
        engine.resetHandler = ^{ [weakEngine startAndReturnError:nil]; };
        [frogsEngines setObject:engine forKey:c];
    }
    [engine startAndReturnError:nil];
    return engine;
}

extern "C" int FrogsHapticsSupport()
{
    if (@available(iOS 14.0, tvOS 14.0, macOS 11.0, *))
    {
        for (GCController *c in [GCController controllers])
        {
            if (c.extendedGamepad != nil && c.haptics != nil) return 1;
        }
    }
    return 0;
}

extern "C" void FrogsHapticsPlay(float intensity, float sharpness, float seconds, int detailed)
{
    if (@available(iOS 14.0, tvOS 14.0, macOS 11.0, *))
    {
        for (GCController *c in [GCController controllers])
        {
            CHHapticEngine *engine = FrogsEngineFor(c);
            if (engine == nil) continue;

            CHHapticEventParameter *i = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticIntensity value:intensity];
            CHHapticEventParameter *s = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticSharpness value:sharpness];
            NSMutableArray *events = [NSMutableArray array];
            NSArray *curves = @[];
            if (detailed)
            {
                [events addObject:[[CHHapticEvent alloc] initWithEventType:CHHapticEventTypeHapticTransient parameters:@[i, s] relativeTime:0]];
                CHHapticParameterCurveControlPoint *from = [[CHHapticParameterCurveControlPoint alloc] initWithRelativeTime:0 value:1.0f];
                CHHapticParameterCurveControlPoint *to = [[CHHapticParameterCurveControlPoint alloc] initWithRelativeTime:seconds value:0.0f];
                curves = @[[[CHHapticParameterCurve alloc] initWithParameterID:CHHapticDynamicParameterIDHapticIntensityControl
                                                                 controlPoints:@[from, to] relativeTime:0]];
            }
            [events addObject:[[CHHapticEvent alloc] initWithEventType:CHHapticEventTypeHapticContinuous parameters:@[i, s]
                                                          relativeTime:0 duration:seconds]];

            NSError *error = nil;
            CHHapticPattern *pattern = [[CHHapticPattern alloc] initWithEvents:events parameterCurves:curves error:&error];
            if (pattern == nil) continue;
            id<CHHapticPatternPlayer> player = [engine createPlayerWithPattern:pattern error:&error];
            if (player == nil) continue;
            [player startAtTime:CHHapticTimeImmediate error:&error];
        }
    }
}

extern "C" void FrogsHapticsStop()
{
    if (@available(iOS 14.0, tvOS 14.0, macOS 11.0, *))
    {
        if (frogsEngines == nil) return;
        for (CHHapticEngine *engine in [[frogsEngines objectEnumerator] allObjects])
        {
            [engine stopWithCompletionHandler:nil]; // restarted by the next FrogsHapticsPlay
        }
    }
}

#if TARGET_OS_IOS
static CHHapticEngine *frogsPhoneEngine;

extern "C" int FrogsPhoneHapticsSupport()
{
    if (@available(iOS 13.0, *))
    {
        return [CHHapticEngine capabilitiesForHardware].supportsHaptics ? 1 : 0;
    }
    return 0;
}

extern "C" void FrogsPhoneHapticsPlay(float intensity, float sharpness, float seconds)
{
    if (@available(iOS 13.0, *))
    {
        if (![CHHapticEngine capabilitiesForHardware].supportsHaptics) return;
        NSError *error = nil;
        if (frogsPhoneEngine == nil)
        {
            frogsPhoneEngine = [[CHHapticEngine alloc] initAndReturnError:&error];
            if (frogsPhoneEngine == nil) return;
            frogsPhoneEngine.playsHapticsOnly = YES;
            frogsPhoneEngine.autoShutdownEnabled = YES;
            __weak CHHapticEngine *weakEngine = frogsPhoneEngine;
            frogsPhoneEngine.resetHandler = ^{ [weakEngine startAndReturnError:nil]; };
        }
        [frogsPhoneEngine startAndReturnError:&error];

        CHHapticEventParameter *i = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticIntensity value:intensity];
        CHHapticEventParameter *s = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticSharpness value:sharpness];
        NSMutableArray *events = [NSMutableArray arrayWithObject:
            [[CHHapticEvent alloc] initWithEventType:CHHapticEventTypeHapticTransient parameters:@[i, s] relativeTime:0]];
        NSArray *curves = @[];
        if (seconds > 0.12f)
        {
            CHHapticEventParameter *soft = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticIntensity value:intensity * 0.7f];
            [events addObject:[[CHHapticEvent alloc] initWithEventType:CHHapticEventTypeHapticContinuous parameters:@[soft, s]
                                                          relativeTime:0.02 duration:seconds]];
            CHHapticParameterCurveControlPoint *from = [[CHHapticParameterCurveControlPoint alloc] initWithRelativeTime:0 value:1.0f];
            CHHapticParameterCurveControlPoint *to = [[CHHapticParameterCurveControlPoint alloc] initWithRelativeTime:seconds value:0.0f];
            curves = @[[[CHHapticParameterCurve alloc] initWithParameterID:CHHapticDynamicParameterIDHapticIntensityControl
                                                             controlPoints:@[from, to] relativeTime:0.02]];
        }
        CHHapticPattern *pattern = [[CHHapticPattern alloc] initWithEvents:events parameterCurves:curves error:&error];
        if (pattern == nil) return;
        id<CHHapticPatternPlayer> player = [frogsPhoneEngine createPlayerWithPattern:pattern error:&error];
        [player startAtTime:CHHapticTimeImmediate error:&error];
    }
}
#endif
