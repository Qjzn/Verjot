import { Config } from "@remotion/cli/config";

Config.setVideoImageFormat("png");
Config.setConcurrency(4);
Config.setChromiumOpenGlRenderer("angle");
// use the Chrome already on this machine: the bundled headless shell download is slow here
Config.setBrowserExecutable("C:/Program Files/Google/Chrome/Application/chrome.exe");
